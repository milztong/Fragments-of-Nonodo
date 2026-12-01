from __future__ import annotations

import json
import threading
import unittest
import urllib.error
import urllib.request

from services.campaign_ai_worker.contracts import ContractError, parse_request
from services.campaign_ai_worker.engine import (
    OllamaCampaignEngine,
    TemplateCampaignEngine,
    build_campaign_slots,
    build_campaign_edges,
    build_plan_json_schema,
    build_response,
)
from services.campaign_ai_worker.prompting import build_messages
from services.campaign_ai_worker.server import create_server


def valid_payload() -> dict[str, object]:
    return {
        "formatVersion": 2,
        "requestId": "campaign-request-001",
        "theme": "Ruins under a dark moon",
        "languageCode": "en",
        "length": "Short",
        "difficulty": "Standard",
        "seed": 42,
        "allowedContent": {
            "encounters": [
                {"id": "encounter.opening", "displayName": "Opening", "allowedKinds": ["Battle"]},
                {"id": "encounter.elite", "displayName": "Guardian", "allowedKinds": ["EliteBattle"]},
                {"id": "encounter.boss", "displayName": "Final Enemy", "allowedKinds": ["BossBattle"]},
            ],
            "rewardTemplates": [
                {"templateId": "campaign.base/reward-a", "kind": "Card"},
                {"templateId": "campaign.base/reward-b", "kind": "Card"},
                {"templateId": "campaign.base/reward-c", "kind": "Weapon"},
            ],
        },
        "invalidDraft": None,
        "issues": None,
    }


class ContractTests(unittest.TestCase):
    def test_unknown_root_field_is_rejected(self) -> None:
        payload = valid_payload()
        payload["damage"] = 999
        with self.assertRaises(ContractError):
            parse_request(payload, repair=False)

    def test_generation_rejects_repair_fields(self) -> None:
        payload = valid_payload()
        payload["issues"] = ["InvalidGraph"]
        with self.assertRaises(ContractError):
            parse_request(payload, repair=False)

    def test_template_output_uses_only_allowlisted_content(self) -> None:
        request = parse_request(valid_payload(), repair=False)
        response = build_response(TemplateCampaignEngine(), request, repair=False)
        allowed_encounters = {item.id for item in request.encounters}
        allowed_rewards = {item.template_id for item in request.reward_templates}

        self.assertEqual(5, len(response["nodes"]))
        self.assertEqual(1, sum(node["kind"] == "BossBattle" for node in response["nodes"]))
        self.assertTrue(all(
            node["encounterId"] in allowed_encounters
            for node in response["nodes"]
            if node["kind"] != "Reward"
        ))
        self.assertTrue(all(
            reward["templateId"] in allowed_rewards
            for node in response["nodes"]
            for reward in node["rewards"]
        ))
        nodes = {node["id"]: node for node in response["nodes"]}
        self.assertEqual(["node-2", "node-3"], nodes["node-1"]["nextNodeIds"])
        self.assertEqual(["node-4"], nodes["node-2"]["nextNodeIds"])
        self.assertEqual(["node-4"], nodes["node-3"]["nextNodeIds"])
        self.assertEqual("Battle", nodes["node-2"]["kind"])
        self.assertEqual([], nodes["node-2"]["rewards"])
        self.assertEqual("EliteBattle", nodes["node-3"]["kind"])
        self.assertEqual(1, len(nodes["node-3"]["rewards"]))
        self.assertEqual("Reward", nodes["node-4"]["kind"])

    def test_prompt_contains_allowlists_but_no_balance_values(self) -> None:
        request = parse_request(valid_payload(), repair=False)
        messages = build_messages(
            request,
            repair=False,
            slots=build_campaign_slots(request),
        )
        prompt = messages[-1]["content"]
        system_prompt = messages[0]["content"]
        self.assertIn("encounter.boss", prompt)
        self.assertIn("campaign.base/reward-c", prompt)
        self.assertIn("forbiddenDisplayNames", prompt)
        self.assertIn("Opening", prompt)
        self.assertIn("Every name", system_prompt)
        self.assertIn("English", prompt)
        self.assertIn("Reward names", system_prompt)
        self.assertNotIn("damage", prompt.lower())

    def test_ollama_endpoint_must_be_loopback(self) -> None:
        with self.assertRaises(ValueError):
            OllamaCampaignEngine(endpoint="https://example.com")

    def test_model_schema_requires_complete_node_shape(self) -> None:
        request = parse_request(valid_payload(), repair=False)
        slots = build_campaign_slots(request)
        schema = build_plan_json_schema(request, slots)
        nodes = schema["properties"]["nodes"]  # type: ignore[index]
        properties = nodes["properties"]  # type: ignore[index]

        self.assertEqual(["node-1", "node-2", "node-3", "node-4", "node-5"], nodes["required"])
        self.assertEqual(["encounter.opening"], properties["node-1"]["properties"]["encounterId"]["enum"])
        self.assertEqual(0, properties["node-2"]["properties"]["rewardTemplateIds"]["minItems"])
        self.assertEqual(1, properties["node-3"]["properties"]["rewardTemplateIds"]["minItems"])
        self.assertEqual(3, properties["node-4"]["properties"]["rewardTemplateIds"]["minItems"])
        self.assertEqual(3, properties["node-2"]["properties"]["displayName"]["minLength"])
        self.assertEqual(80, properties["node-2"]["properties"]["displayName"]["maxLength"])
        self.assertEqual(12, properties["node-2"]["properties"]["description"]["minLength"])
        self.assertEqual(160, properties["node-2"]["properties"]["description"]["maxLength"])
        self.assertEqual(["encounter.boss"], properties["node-5"]["properties"]["encounterId"]["enum"])

    def test_controlled_edges_create_reachable_diamonds(self) -> None:
        edges = build_campaign_edges(8)

        self.assertEqual(["node-2", "node-3"], edges["node-1"])
        self.assertEqual(["node-4"], edges["node-2"])
        self.assertEqual(["node-4"], edges["node-3"])
        self.assertEqual(["node-5", "node-6"], edges["node-4"])
        self.assertEqual(["node-7"], edges["node-5"])
        self.assertEqual(["node-7"], edges["node-6"])
        self.assertEqual(["node-8"], edges["node-7"])
        self.assertEqual([], edges["node-8"])


class HttpTests(unittest.TestCase):
    def test_generate_endpoint_returns_json_draft(self) -> None:
        server = create_server("127.0.0.1", 0)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            request = urllib.request.Request(
                f"http://127.0.0.1:{server.server_port}/v1/campaigns/generate",
                data=json.dumps(valid_payload()).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with urllib.request.urlopen(request, timeout=5) as response:
                result = json.loads(response.read())
            self.assertEqual("application/json", response.headers.get_content_type())
            self.assertEqual("local-ai-worker", result["provider"])
            self.assertEqual("deterministic-campaign-template-v3", result["model"])
            self.assertEqual(["node-1"], result["entryNodeIds"])
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)

    def test_invalid_request_returns_bad_request(self) -> None:
        payload = valid_payload()
        payload["allowedContent"] = {"encounters": [], "rewardTemplates": []}
        server = create_server("127.0.0.1", 0)
        thread = threading.Thread(target=server.serve_forever, daemon=True)
        thread.start()
        try:
            request = urllib.request.Request(
                f"http://127.0.0.1:{server.server_port}/v1/campaigns/generate",
                data=json.dumps(payload).encode("utf-8"),
                headers={"Content-Type": "application/json"},
                method="POST",
            )
            with self.assertRaises(urllib.error.HTTPError) as context:
                urllib.request.urlopen(request, timeout=5)
            self.assertEqual(400, context.exception.code)
        finally:
            server.shutdown()
            server.server_close()
            thread.join(timeout=5)


if __name__ == "__main__":
    unittest.main()
