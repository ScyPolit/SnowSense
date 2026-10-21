"""Finite app UI intents. No shell, filesystem or unrestricted tool execution."""
import json
import re
from typing import Literal

from pydantic import BaseModel, model_validator


class AppAction(BaseModel):
    name: Literal["start_mode", "navigate", "pause", "resume", "recalibrate", "select_equipment"]
    mode: Literal["sport", "tutorial", "competition"] | None = None
    screen: Literal["main_menu", "mode_select", "track_select", "settings", "equipment", "calibration"] | None = None
    equipmentId: Literal["all_mountain", "carving", "racing"] | None = None

    @model_validator(mode="after")
    def require_arguments(self):
        if self.name == "start_mode" and self.mode is None:
            raise ValueError("mode required")
        if self.name == "navigate" and self.screen is None:
            raise ValueError("screen required")
        if self.name == "select_equipment" and self.equipmentId is None:
            raise ValueError("equipment required")
        return self


ACTION_CONTEXT = (
    "你有应用操作能力。仅输出JSON对象，不加代码块："
    '{"reply":"简短中文","action":null或{"name":"start_mode","mode":"competition"}}。'
    "action只能是start_mode(mode=sport/tutorial/competition)、navigate(screen=main_menu/mode_select/track_select/settings/equipment/calibration)、"
    "pause、resume、recalibrate、select_equipment(equipmentId=all_mountain/carving/racing)。"
    "用户明确要求执行时才返回action；询问怎么操作、否定、含糊请求必须action=null。"
    "例如帮我开一场竞技模式返回start_mode/competition；打开装备返回navigate/equipment；别开始比赛不能执行。"
    "尚未执行动作，不要声称已经完成；应用会验证并执行，再播报真实结果。"
    "尚未校准时也返回start_mode，客户端负责引导校准并延后开始。打开装备或设置不要求先校准。"
    "当前控制：实体双杆竖直触地校准左右杆长；触雪后向后撑杖前移，向前推杖后移，向左撑杖右移，向右撑杖左移，可斜向移动。回杆前抬杖，悬空回杆不产生驱动力。"
    "静止植杖有阻力，前方插杖减速，扳机紧急刹车。无需按握持键也能触雪，握持键可加强模拟杆压。"
    "摇杆控制模拟身体倾角；头显姿态和无控制为可选来源。保持真实相机追踪，不把模拟身体角度当作真实腿脚或重心测量。"
    "B键唤醒本身不产生暂停动作，可以边滑边问；start_mode等列出的显式请求仍按动作协议处理。"
)


def exact_app_action(utterance: str) -> AppAction | None:
    """Narrow fallback for explicit commands; questions and compound utterances do not match."""
    text = re.sub(r"\s+", "", utterance).strip("。！!.，,")
    text = re.sub(r"^(?:(?:请|帮我|麻烦你|麻烦|给我|现在|我想要|我想))+", "", text)
    text = re.sub(r"(?:一下|吧)$", "", text)
    for mode, label in (("competition", "竞技"), ("sport", "运动"), ("tutorial", "教学辅助|教学")):
        if re.fullmatch(r"(?:开|开始|开启|进入|来|切换到)(?:一场|一次|一个)?(?:" + label + r")(?:模式|比赛)?", text):
            return AppAction(name="start_mode", mode=mode)
    for screen, label in (("equipment", "(?:滑雪)?装备"), ("settings", "设置"), ("main_menu", "主菜单"), ("track_select", "(?:滑雪)?赛道|雪道")):
        if re.fullmatch(r"(?:打开|进入|返回|回到)(?:" + label + r")(?:页|页面|界面)?", text):
            return AppAction(name="navigate", screen=screen)
    if re.fullmatch(r"暂停(?:滑行|游戏)?", text):
        return AppAction(name="pause")
    if re.fullmatch(r"(?:继续|恢复)(?:滑行|游戏)", text):
        return AppAction(name="resume")
    if re.fullmatch(r"(?:重新|再次)?校准(?:方向和高度)?", text):
        return AppAction(name="recalibrate")
    return None


def decode_reply(raw: str, utterance: str, enabled: bool) -> tuple[str, AppAction | None]:
    if not enabled:
        return raw, None
    text = raw.strip()
    if text.startswith("```"):
        text = re.sub(r"^```(?:json)?\s*|\s*```$", "", text, flags=re.I)
    text_only = bool(re.search(r"不要|别(?:给我)?(?:开|进|切|换|重|停)|不想|取消|怎么|如何|为什么|什么是|能否介绍|[？?]|吗[。！!]*$", utterance.strip()))
    try:
        payload = json.loads(text)
        if not isinstance(payload, dict) or not isinstance(payload.get("reply"), str):
            raise ValueError("invalid assistant response")
        reply = payload["reply"].strip()[:600]
        if not reply:
            raise ValueError("empty assistant response")
        action = exact_app_action(utterance) or (AppAction.model_validate(payload["action"]) if payload.get("action") else None)
    except (ValueError, TypeError, KeyError):
        direct = exact_app_action(utterance)
        if direct:
            return "将按你的明确请求交由应用验证并执行。", direct
        # A model may answer an informational question in prose despite the JSON request.
        # Read that answer without any action; never recover an action from prose or broken JSON.
        if text_only and not text.startswith(("{", "[", "```")) and re.search(r"[\u4e00-\u9fff]", text):
            return text[:600], None
        return "未能解析教练的操作建议，请重试或使用界面按钮。", None
    # A question or negative utterance must never change modes or discard a run.
    if text_only:
        action = None
    if not re.search(r"帮我|打开|开始|开启|来一|开一|进入|切换|换成|暂停|继续|恢复|校准|返回|回到|选择|设置为", utterance):
        action = None
    return reply, action
