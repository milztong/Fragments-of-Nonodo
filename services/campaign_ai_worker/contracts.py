from __future__ import annotations

from dataclasses import dataclass
from typing import Any

FORMAT_VERSION = 2
NODE_KINDS = {"Battle", "Reward", "EliteBattle", "BossBattle"}
REWARD_KINDS = {"Card", "Weapon"}
LENGTHS = {"Short": 5, "Standard": 8, "Long": 11}
DIFFICULTIES = {"Relaxed", "Standard", "Brutal"}
MAXIMUM_TEXT_LENGTH = 160


class ContractError(ValueError):
    pass


@dataclass(frozen=True)
class AllowedEncounter:
    id: str
    display_name: str
    allowed_kinds: tuple[str, ...]


@dataclass(frozen=True)
class AllowedReward:
    template_id: str
    kind: str


@dataclass(frozen=True)
class CampaignRequest:
    request_id: str
    theme: str
    language_code: str
    length: str
    difficulty: str
    seed: int
    encounters: tuple[AllowedEncounter, ...]
    reward_templates: tuple[AllowedReward, ...]
    invalid_draft: dict[str, Any] | None = None
    issues: tuple[str, ...] | None = None

    @property
    def target_node_count(self) -> int:
        return LENGTHS[self.length]


def parse_request(payload: Any, *, repair: bool) -> CampaignRequest:
    root = _object(payload, "request")
    expected = {
        "formatVersion",
        "requestId",
        "theme",
        "languageCode",
        "length",
        "difficulty",
        "seed",
        "allowedContent",
        "invalidDraft",
        "issues",
    }
    _exact_fields(root, expected)
    if root["formatVersion"] != FORMAT_VERSION:
        raise ContractError("Unsupported format version.")
    request_id = _identifier(root["requestId"], "requestId")
    theme = _text(root["theme"], "theme", 120)
    language_code = _language_code(root["languageCode"])
    length = _choice(root["length"], LENGTHS, "length")
    difficulty = _choice(root["difficulty"], DIFFICULTIES, "difficulty")
    seed = root["seed"]
    if isinstance(seed, bool) or not isinstance(seed, int) or seed < 0 or seed > 2_147_483_647:
        raise ContractError("seed is invalid.")

    allowed = _object(root["allowedContent"], "allowedContent")
    _exact_fields(allowed, {"encounters", "rewardTemplates"})
    encounters = tuple(_parse_encounter(item) for item in _list(allowed["encounters"], "encounters", 1, 64))
    rewards = tuple(_parse_reward(item) for item in _list(allowed["rewardTemplates"], "rewardTemplates", 3, 128))
    _unique((item.id for item in encounters), "encounter ids")
    _unique((item.template_id for item in rewards), "reward template ids")

    invalid_draft = root["invalidDraft"]
    issues = root["issues"]
    if repair:
        invalid_draft = _object(invalid_draft, "invalidDraft")
        _validate_draft_body(invalid_draft)
        issue_list = _list(issues, "issues", 1, 16)
        parsed_issues = tuple(_text(item, "issue", 64) for item in issue_list)
    elif invalid_draft is not None or issues is not None:
        raise ContractError("Generation request cannot contain repair fields.")
    else:
        parsed_issues = None

    return CampaignRequest(
        request_id=request_id,
        theme=theme,
        language_code=language_code,
        length=length,
        difficulty=difficulty,
        seed=seed,
        encounters=encounters,
        reward_templates=rewards,
        invalid_draft=invalid_draft,
        issues=parsed_issues,
    )


def parse_model_draft(payload: Any) -> dict[str, Any]:
    draft = _object(payload, "model draft")
    _exact_fields(draft, {"nodes", "entryNodeIds"})
    _validate_draft_body(draft)
    return draft


def _parse_encounter(payload: Any) -> AllowedEncounter:
    item = _object(payload, "encounter")
    _exact_fields(item, {"id", "displayName", "allowedKinds"})
    kinds = tuple(
        _choice(value, NODE_KINDS - {"Reward"}, "allowedKind")
        for value in _list(item["allowedKinds"], "allowedKinds", 1, 3)
    )
    return AllowedEncounter(
        _identifier(item["id"], "encounter id", allow_slash=True),
        _text(item["displayName"], "displayName", 80),
        kinds,
    )


def _parse_reward(payload: Any) -> AllowedReward:
    item = _object(payload, "reward template")
    _exact_fields(item, {"templateId", "kind"})
    return AllowedReward(
        _identifier(item["templateId"], "templateId", allow_slash=True),
        _choice(item["kind"], REWARD_KINDS, "reward kind"),
    )


def _validate_draft_body(draft: dict[str, Any]) -> None:
    nodes = _list(draft.get("nodes"), "nodes", 1, 12)
    entries = _list(draft.get("entryNodeIds"), "entryNodeIds", 1, 1)
    for entry in entries:
        _identifier(entry, "entry node id")
    for raw_node in nodes:
        node = _object(raw_node, "node")
        _exact_fields(node, {"id", "displayName", "description", "kind", "encounterId", "nextNodeIds", "rewards"})
        _identifier(node["id"], "node id")
        _text(node["displayName"], "displayName", 80)
        _text(node["description"], "description", 160)
        _choice(node["kind"], NODE_KINDS, "node kind")
        if node["encounterId"] is not None:
            _identifier(node["encounterId"], "encounterId", allow_slash=True)
        for next_id in _list(node["nextNodeIds"], "nextNodeIds", 0, 3):
            _identifier(next_id, "next node id")
        for raw_reward in _list(node["rewards"], "rewards", 0, 3):
            reward = _object(raw_reward, "reward")
            _exact_fields(reward, {"id", "templateId"})
            _identifier(reward["id"], "reward id")
            _identifier(reward["templateId"], "reward template id", allow_slash=True)


def _object(value: Any, name: str) -> dict[str, Any]:
    if not isinstance(value, dict):
        raise ContractError(f"{name} must be an object.")
    return value


def _list(value: Any, name: str, minimum: int, maximum: int) -> list[Any]:
    if not isinstance(value, list) or not minimum <= len(value) <= maximum:
        raise ContractError(f"{name} has an invalid item count.")
    return value


def _exact_fields(value: dict[str, Any], expected: set[str]) -> None:
    if set(value) != expected:
        raise ContractError("Object contains missing or unknown fields.")


def _text(value: Any, name: str, maximum: int = MAXIMUM_TEXT_LENGTH) -> str:
    if not isinstance(value, str) or not value.strip() or len(value) > maximum or any(ord(char) < 32 for char in value):
        raise ContractError(f"{name} is invalid.")
    return value.strip()


def _identifier(value: Any, name: str, *, allow_slash: bool = False) -> str:
    text = _text(value, name, 96)
    separators = ".-/" if allow_slash else ".-"
    if not "a" <= text[0] <= "z" or not all(
        "a" <= char <= "z" or "0" <= char <= "9" or char in separators
        for char in text
    ):
        raise ContractError(f"{name} is invalid.")
    if text[-1] in separators or any(a in separators and b in separators for a, b in zip(text, text[1:])):
        raise ContractError(f"{name} is invalid.")
    return text


def _language_code(value: Any) -> str:
    text = _text(value, "languageCode", 16)
    parts = text.split("-")
    if not 1 <= len(parts) <= 2 or not 2 <= len(parts[0]) <= 3 or not all(part.isalpha() for part in parts):
        raise ContractError("languageCode is invalid.")
    if len(parts) == 2 and len(parts[1]) != 2:
        raise ContractError("languageCode is invalid.")
    return text


def _choice(value: Any, options: Any, name: str) -> str:
    if not isinstance(value, str) or value not in options:
        raise ContractError(f"{name} is invalid.")
    return value


def _unique(values: Any, name: str) -> None:
    entries = list(values)
    if len(entries) != len(set(entries)):
        raise ContractError(f"{name} must be unique.")
