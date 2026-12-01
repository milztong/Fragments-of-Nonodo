from __future__ import annotations

import json

from .contracts import CampaignRequest


SYSTEM_PROMPT = """You theme a validated roguelike card-game campaign plan.
Return JSON only. Never invent slot IDs, encounter IDs, reward template IDs,
rules, damage, cards, weapons, or numeric balance. Fill every supplied slot once.
Do not change slot order or kind. Use only IDs from each slot's allowlist.
Write every displayName and description strictly in the requested output language.
The explicit outputLanguage field is authoritative. Never translate German output
to English and never default to English. Every name
must be unique, newly written for this route, and visibly connected to the theme.
Write one short atmospheric description for every node in that same language.
Descriptions must be 12 to 160 characters and must not mention damage, stats,
cards, balance, or other mechanics.
Never copy or lightly punctuate a name from forbiddenDisplayNames. Battle names
describe a dangerous place or confrontation, Reward names describe a refuge,
cache, discovery, or event, EliteBattle names signal an exceptional threat, and
BossBattle names describe a unique final showdown. Do not use an enemy's catalog
display name as a node name. When repairing naming issues, replace every weak,
copied, or repeated displayName, not just one of them. A Safe route must sound
less threatening than its sibling Risky route. Risky routes must clearly signal
greater danger and an exceptional victory prize without inventing its mechanics."""


def build_messages(
    request: CampaignRequest,
    *,
    repair: bool,
    slots: list[dict[str, object]],
) -> list[dict[str, str]]:
    input_document: dict[str, object] = {
        "task": "repair_campaign" if repair else "generate_campaign",
        "theme": request.theme,
        "outputLanguage": _language_instruction(request.language_code),
        "length": request.length,
        "targetNodeCount": request.target_node_count,
        "difficulty": request.difficulty,
        "seed": request.seed,
        "allowedEncounters": [
            {
                "id": item.id,
                "displayName": item.display_name,
                "allowedKinds": list(item.allowed_kinds),
            }
            for item in request.encounters
        ],
        "allowedRewardTemplates": [
            {"templateId": item.template_id, "kind": item.kind}
            for item in request.reward_templates
        ],
        "nameRules": {
            "allUnique": True,
            "language": _language_instruction(request.language_code),
            "forbiddenDisplayNames": [item.display_name for item in request.encounters],
            "Battle": "dangerous place or confrontation",
            "Reward": "refuge, cache, discovery, or non-combat event",
            "EliteBattle": "exceptional threat",
            "BossBattle": "unique final showdown",
        },
        "requiredSlots": slots,
        "requiredOutput": {
            "nodes": {
                "slot-id": {
                    "displayName": "visible thematic name",
                    "description": "one short atmospheric sentence",
                    "encounterId": "allowed id or null",
                    "rewardTemplateIds": ["allowed-template-id"],
                }
            }
        },
    }
    if repair:
        input_document["invalidDraft"] = request.invalid_draft
        input_document["validationIssues"] = list(request.issues or ())
    return [
        {"role": "system", "content": SYSTEM_PROMPT},
        {"role": "user", "content": json.dumps(input_document, separators=(",", ":"), ensure_ascii=False)},
    ]


def _language_instruction(language_code: str) -> str:
    names = {
        "de": "German (Deutsch); every visible word must be German",
        "de-DE": "German (Deutsch); every visible word must be German",
        "en": "English",
        "en-US": "English",
    }
    return names.get(language_code, f"language identified by BCP-47 code {language_code}")
