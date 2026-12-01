from __future__ import annotations

import json
import random
import urllib.error
import urllib.request
import uuid
from dataclasses import dataclass
from typing import Protocol

from .contracts import FORMAT_VERSION, CampaignRequest, ContractError, parse_model_draft
from .prompting import build_messages


def build_campaign_slots(request: CampaignRequest) -> list[dict[str, object]]:
    encounters_by_kind = {
        kind: [item.id for item in request.encounters if kind in item.allowed_kinds]
        for kind in ("Battle", "EliteBattle", "BossBattle")
    }
    if not encounters_by_kind["Battle"] or not encounters_by_kind["BossBattle"]:
        raise InvalidModelOutputError("Catalog lacks required campaign encounter roles.")
    edges = build_campaign_edges(request.target_node_count)
    safe_nodes, risky_nodes, merge_nodes = build_branch_roles(request.target_node_count)
    slots: list[dict[str, object]] = []
    for index in range(request.target_node_count):
        node_id = f"node-{index + 1}"
        if index == request.target_node_count - 1:
            kind = "BossBattle"
            route_role = "Finale"
        elif node_id in risky_nodes and encounters_by_kind["EliteBattle"]:
            kind = "EliteBattle"
            route_role = "Risky"
        elif node_id in safe_nodes:
            kind = "Battle"
            route_role = "Safe"
        elif node_id in merge_nodes:
            kind = "Reward"
            route_role = "SharedReward"
        else:
            kind = "Battle"
            route_role = "MainRoute"
        reward_count = 3 if kind == "Reward" else 1 if route_role == "Risky" else 0
        slots.append({
            "id": node_id,
            "kind": kind,
            "routeRole": route_role,
            "nextNodeIds": edges[node_id],
            "allowedEncounterIds": [] if kind == "Reward" else encounters_by_kind[kind],
            "allowedRewardTemplateIds": (
                [item.template_id for item in request.reward_templates]
                if reward_count > 0
                else []
            ),
            "rewardCount": reward_count,
        })
    return slots


def build_campaign_edges(node_count: int) -> dict[str, list[str]]:
    if node_count < 5:
        raise InvalidModelOutputError("A branching campaign requires at least five nodes.")

    edges = {
        f"node-{index + 1}": [f"node-{index + 2}"]
        for index in range(node_count - 1)
    }
    edges[f"node-{node_count}"] = []

    # Replace consecutive stretches with deterministic diamonds. The model cannot
    # alter these edges, so every generated branch remains reachable and acyclic.
    branch_starts = range(0, node_count - 3, 3)
    for start in branch_starts:
        source = f"node-{start + 1}"
        left = f"node-{start + 2}"
        right = f"node-{start + 3}"
        merge = f"node-{start + 4}"
        edges[source] = [left, right]
        edges[left] = [merge]
        edges[right] = [merge]
    return edges


def build_branch_roles(node_count: int) -> tuple[set[str], set[str], set[str]]:
    if node_count < 5:
        raise InvalidModelOutputError("A branching campaign requires at least five nodes.")

    safe_nodes: set[str] = set()
    risky_nodes: set[str] = set()
    merge_nodes: set[str] = set()
    for start in range(0, node_count - 3, 3):
        safe_nodes.add(f"node-{start + 2}")
        risky_nodes.add(f"node-{start + 3}")
        merge_nodes.add(f"node-{start + 4}")
    return safe_nodes, risky_nodes, merge_nodes


def build_plan_json_schema(
    request: CampaignRequest,
    slots: list[dict[str, object]],
) -> dict[str, object]:
    reward_template_ids = [item.template_id for item in request.reward_templates]
    node_properties: dict[str, object] = {}
    for slot in slots:
        slot_id = str(slot["id"])
        is_reward = slot["kind"] == "Reward"
        reward_count = int(slot["rewardCount"])
        node_properties[slot_id] = {
            "type": "object",
            "additionalProperties": False,
            "required": ["displayName", "description", "encounterId", "rewardTemplateIds"],
            "properties": {
                "displayName": {"type": "string", "minLength": 3, "maxLength": 80},
                "description": {"type": "string", "minLength": 12, "maxLength": 160},
                "encounterId": (
                    {"type": "null"}
                    if is_reward
                    else {"type": "string", "enum": slot["allowedEncounterIds"]}
                ),
                "rewardTemplateIds": {
                    "type": "array",
                    "minItems": reward_count,
                    "maxItems": reward_count,
                    "items": {"type": "string", "enum": reward_template_ids},
                },
            },
        }
    return {
        "type": "object",
        "additionalProperties": False,
        "required": ["nodes"],
        "properties": {
            "nodes": {
                "type": "object",
                "additionalProperties": False,
                "required": [str(slot["id"]) for slot in slots],
                "properties": node_properties,
            },
        },
    }


class CampaignEngine(Protocol):
    provider_name: str
    model_name: str

    def generate(self, request: CampaignRequest, *, repair: bool) -> dict[str, object]: ...


class ModelUnavailableError(RuntimeError):
    pass


class InvalidModelOutputError(RuntimeError):
    pass


@dataclass(frozen=True)
class EngineResult:
    draft: dict[str, object]
    provider_request_id: str


class TemplateCampaignEngine:
    provider_name = "local-ai-worker"
    model_name = "deterministic-campaign-template-v3"

    def generate(self, request: CampaignRequest, *, repair: bool) -> dict[str, object]:
        del repair
        rng = random.Random(request.seed)
        battle_encounters = [item for item in request.encounters if "Battle" in item.allowed_kinds]
        elite_encounters = [item for item in request.encounters if "EliteBattle" in item.allowed_kinds]
        boss_encounters = [item for item in request.encounters if "BossBattle" in item.allowed_kinds]
        if not battle_encounters or not boss_encounters:
            raise InvalidModelOutputError("Catalog lacks required encounter roles.")

        reward_ids = [item.template_id for item in request.reward_templates]
        nodes: list[dict[str, object]] = []
        slots = build_campaign_slots(request)
        count = len(slots)
        reward_number = 0
        battle_number = 0
        for index, slot in enumerate(slots):
            next_ids = list(slot["nextNodeIds"])
            reward_count = int(slot["rewardCount"])
            selected_rewards = [
                reward_ids[(index + offset) % len(reward_ids)]
                for offset in range(reward_count)
            ]
            if slot["kind"] == "BossBattle":
                encounter = rng.choice(boss_encounters)
                node = _battle_node(
                    index,
                    "BossBattle",
                    encounter.id,
                    "Testfinale",
                    next_ids,
                    selected_rewards,
                )
            elif slot["kind"] == "EliteBattle" and elite_encounters:
                encounter = rng.choice(elite_encounters)
                node = _battle_node(
                    index,
                    "EliteBattle",
                    encounter.id,
                    "Riskanter Testelitepfad",
                    next_ids,
                    selected_rewards,
                )
            elif slot["kind"] == "Reward":
                reward_number += 1
                selected = [reward_ids[(reward_number - 1 + offset) % len(reward_ids)] for offset in range(3)]
                node = {
                    "id": f"node-{index + 1}",
                    "displayName": f"Beutewahl {reward_number}",
                    "description": "Eine kurze Atempause birgt drei unbekannte Funde.",
                    "kind": "Reward",
                    "encounterId": None,
                    "nextNodeIds": next_ids,
                    "rewards": [
                        {"id": f"reward-{reward_number}-{slot + 1}", "templateId": template_id}
                        for slot, template_id in enumerate(selected)
                    ],
                }
            else:
                battle_number += 1
                encounter = battle_encounters[(battle_number - 1) % len(battle_encounters)]
                node = _battle_node(
                    index,
                    "Battle",
                    encounter.id,
                    (
                        f"Sicherer Testpfad {battle_number}"
                        if slot["routeRole"] == "Safe"
                        else f"Testkampf {battle_number}"
                    ),
                    next_ids,
                    selected_rewards,
                )
            nodes.append(node)
        return {"nodes": nodes, "entryNodeIds": ["node-1"]}


class OllamaCampaignEngine:
    provider_name = "local-ollama"

    def __init__(self, model_name: str = "qwen3:4b", endpoint: str = "http://127.0.0.1:11434") -> None:
        if not endpoint.startswith(("http://127.0.0.1:", "http://localhost:")):
            raise ValueError("Ollama endpoint must be loopback-only.")
        if not model_name or len(model_name) > 120:
            raise ValueError("Model name is invalid.")
        self.model_name = model_name
        self._url = endpoint.rstrip("/") + "/api/chat"

    def generate(self, request: CampaignRequest, *, repair: bool) -> dict[str, object]:
        slots = build_campaign_slots(request)
        payload = {
            "model": self.model_name,
            "messages": build_messages(request, repair=repair, slots=slots),
            "format": build_plan_json_schema(request, slots),
            "think": False,
            "stream": False,
            "options": {"temperature": 0.2, "seed": request.seed},
        }
        http_request = urllib.request.Request(
            self._url,
            data=json.dumps(payload, separators=(",", ":"), ensure_ascii=False).encode("utf-8"),
            headers={"Content-Type": "application/json"},
            method="POST",
        )
        try:
            with urllib.request.urlopen(http_request, timeout=120) as response:
                if response.headers.get_content_type() != "application/json":
                    raise InvalidModelOutputError("Ollama returned an unsupported media type.")
                raw_response = response.read(512 * 1024 + 1)
        except (urllib.error.URLError, TimeoutError) as exception:
            raise ModelUnavailableError("Local Ollama model is unavailable.") from exception
        if len(raw_response) > 512 * 1024:
            raise InvalidModelOutputError("Ollama response is too large.")
        try:
            envelope = json.loads(raw_response)
            content = envelope["message"]["content"]
            if not isinstance(content, str):
                raise TypeError
            plan = json.loads(content)
            return _compile_plan(plan, slots)
        except (KeyError, TypeError, json.JSONDecodeError, ContractError) as exception:
            raise InvalidModelOutputError("Ollama returned an invalid campaign draft.") from exception


def build_response(engine: CampaignEngine, request: CampaignRequest, *, repair: bool) -> dict[str, object]:
    draft = parse_model_draft(engine.generate(request, repair=repair))
    return {
        "formatVersion": FORMAT_VERSION,
        "provider": engine.provider_name,
        "model": engine.model_name,
        "providerRequestId": f"campaign-{uuid.uuid4().hex}",
        "nodes": draft["nodes"],
        "entryNodeIds": draft["entryNodeIds"],
    }


def _battle_node(
    index: int,
    kind: str,
    encounter_id: str,
    display_name: str,
    next_ids: list[str],
    reward_template_ids: list[str],
) -> dict[str, object]:
    descriptions = {
        "Battle": "Ein gefährlicher Gegner versperrt den Weg durch die düstere Route.",
        "EliteBattle": "Eine außergewöhnliche Bedrohung wartet auf den entscheidenden Zweikampf.",
        "BossBattle": "Am Ende der Reise erhebt sich der Herrscher dieser finsteren Welt.",
    }
    return {
        "id": f"node-{index + 1}",
        "displayName": display_name,
        "description": descriptions[kind],
        "kind": kind,
        "encounterId": encounter_id,
        "nextNodeIds": next_ids,
        "rewards": [
            {"id": f"victory-{index + 1}-{reward_index + 1}", "templateId": template_id}
            for reward_index, template_id in enumerate(reward_template_ids)
        ],
    }


def _compile_plan(plan: object, slots: list[dict[str, object]]) -> dict[str, object]:
    if not isinstance(plan, dict) or set(plan) != {"nodes"} or not isinstance(plan["nodes"], dict):
        raise ContractError("Model plan has an invalid root shape.")
    planned_nodes = plan["nodes"]
    expected_ids = [str(slot["id"]) for slot in slots]
    if set(planned_nodes) != set(expected_ids):
        raise ContractError("Model plan does not fill every campaign slot exactly once.")

    nodes: list[dict[str, object]] = []
    for index, slot in enumerate(slots):
        slot_id = str(slot["id"])
        item = planned_nodes[slot_id]
        if not isinstance(item, dict) or set(item) != {
            "displayName",
            "description",
            "encounterId",
            "rewardTemplateIds",
        }:
            raise ContractError("Model plan node has an invalid shape.")
        template_ids = item["rewardTemplateIds"]
        if not isinstance(template_ids, list):
            raise ContractError("Model plan rewards are invalid.")
        next_ids = list(slot["nextNodeIds"])
        nodes.append({
            "id": slot_id,
            "displayName": item["displayName"],
            "description": item["description"],
            "kind": slot["kind"],
            "encounterId": item["encounterId"],
            "nextNodeIds": next_ids,
            "rewards": [
                {"id": f"reward-{index + 1}-{reward_index + 1}", "templateId": template_id}
                for reward_index, template_id in enumerate(template_ids)
            ],
        })
    return parse_model_draft({"nodes": nodes, "entryNodeIds": [expected_ids[0]]})
