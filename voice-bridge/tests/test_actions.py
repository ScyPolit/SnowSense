import json
import pytest

from app.actions import decode_reply, exact_app_action


@pytest.mark.parametrize("name,arguments,utterance", [
    ("start_mode", {"mode": "competition"}, "帮我开一场竞技模式"),
    ("navigate", {"screen": "equipment"}, "帮我打开装备界面"),
    ("pause", {}, "暂停滑行"),
    ("resume", {}, "继续滑行"),
    ("recalibrate", {}, "重新校准方向和高度"),
    ("select_equipment", {"equipmentId": "racing"}, "帮我换成竞速装备"),
])
def test_explicit_app_operations(name, arguments, utterance):
    raw = json.dumps({"reply": "收到操作请求。", "action": {"name": name, **arguments}})
    reply, action = decode_reply(raw, utterance, True)
    assert reply == "收到操作请求。"
    assert action and action.name == name


@pytest.mark.parametrize("utterance", ["不要开始竞技模式", "竞技模式怎么玩？", "怎么打开装备？", "取消比赛"])
def test_questions_and_negative_instructions_do_not_start_races(utterance):
    raw = '{"reply":"收到。","action":{"name":"start_mode","mode":"competition"}}'
    _, action = decode_reply(raw, utterance, True)
    # A question beginning with 怎么 must not execute even when it contains 打开.
    assert action is None


@pytest.mark.parametrize("action", [
    {"name": "run_shell", "command": "anything"},
    {"name": "start_mode"},
    {"name": "navigate", "screen": "billing"},
    {"name": "select_equipment", "equipmentId": "unknown"},
])
def test_unknown_or_incomplete_actions_never_reach_client(action):
    _, result = decode_reply(json.dumps({"reply": "收到。", "action": action}), "帮我打开", True)
    assert result is None


def test_legacy_client_remains_text_only():
    assert decode_reply("先握紧手柄。", "你好", False) == ("先握紧手柄。", None)


def test_malformed_response_is_explicit():
    reply, action = decode_reply("not-json", "帮我打开", True)
    assert action is None and "未能解析" in reply


@pytest.mark.parametrize("utterance,name", [
    ("请帮我开一场竞技模式。", "start_mode"),
    ("我想开启运动模式", "start_mode"),
    ("打开滑雪装备界面", "navigate"),
    ("帮我打开设置一下", "navigate"),
    ("返回主菜单", "navigate"),
    ("暂停滑行", "pause"),
    ("继续滑行", "resume"),
    ("重新校准方向和高度", "recalibrate"),
])
def test_exact_authorized_intents_survive_missing_model_action(utterance,name):
    _, action=decode_reply('{"reply":"收到。","action":null}',utterance,True)
    assert action and action.name==name


@pytest.mark.parametrize("utterance",["不要打开装备", "帮我看看怎么打开装备", "开始竞技模式需要什么", "打开装备？", "帮我打开装备然后删除文件"])
def test_exact_fallback_does_not_expand_questions_or_compound_requests(utterance):
    assert exact_app_action(utterance) is None


def test_exact_command_can_recover_malformed_model_json():
    _,action=decode_reply("not-json","帮我开一场竞技模式",True)
    assert action and action.name=="start_mode" and action.mode=="competition"


def test_plain_explanation_is_read_without_executing_any_action():
    raw="触雪向后撑杖前移，向前推杖后移，向左撑杖右移，向右撑杖左移。"
    assert decode_reply(raw,"怎么用雪杖前后左右移动？",True)==(raw,None)


def test_plain_question_answer_cannot_become_a_navigation_command():
    assert decode_reply("打开装备页即可切换雪板。","怎么打开装备？",True)[1] is None


def test_broken_json_is_not_read_as_a_plain_answer():
    reply,action=decode_reply('{"reply":"触雪向后撑杖',"怎么前移？",True)
    assert action is None and "未能解析" in reply


def test_question_punctuation_prevents_model_navigation_action():
    raw='{"reply":"收到。","action":{"name":"navigate","screen":"equipment"}}'
    assert decode_reply(raw,"打开装备？",True)[1] is None
