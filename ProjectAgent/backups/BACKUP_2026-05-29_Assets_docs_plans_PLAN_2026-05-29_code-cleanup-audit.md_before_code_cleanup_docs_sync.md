# Backup 2026-05-29 before code cleanup docs sync

Source: Assets/docs/plans/PLAN_2026-05-29_code-cleanup-audit.md

```markdown
# PLAN 2026-05-29 Code Cleanup Audit

## 鐘舵€?
绛夊緟鐢ㄦ埛纭銆傜‘璁ゅ墠涓嶄慨鏀?C#銆丳refab銆佸満鏅垨 ScriptableObject銆?
## 鐩爣

妫€鏌ラ」鐩嚜鏈変唬鐮佷腑鐨勪綆璐ㄩ噺/鍐椾綑/璋冭瘯娈嬬暀浠ｇ爜锛屽厛鍋氫竴杞綆椋庨櫓浼樺寲锛屽噺灏戠紪璇戦闄┿€佹棩蹇楀櫔闊冲拰缁存姢璐熸媴銆?
## 宸茶鍙栫殑 Markdown 涓婁笅鏂?
- `Assets/docs/README.md`
- `Assets/docs/STRUCTURE.md`
- `Assets/docs/index/README.md`
- `Assets/docs/index/PROJECT_INDEX.md`
- `Assets/docs/index/DOCS_MAP.md`
- `Assets/docs/project/ARCHITECTURE_OVERVIEW.md`
- `Assets/docs/project/CORE_SYSTEMS.md`
- `Assets/docs/project/INFRA_TESTING.md`
- `Assets/docs/project/INFRA_EDITOR_TOOLS.md`
- `Assets/docs/sessions/SESSION_SUMMARY_2026-05-28-agents-simplify.md`

## 浠ｇ爜妫€鏌ヨ寖鍥?
浼樺厛妫€鏌ラ」鐩嚜鏈変唬鐮侊細

- `Assets/Script`
- `Assets/DataBase`

鏄庣‘涓嶇撼鍏ユ湰杞紭鍖栵細

- `Assets/Plugins`
- `Assets/Samples`
- `Assets/TextMesh Pro/Examples & Extras`
- 鑷姩鐢熸垚浠ｇ爜 `Assets/DataBase/Generator.cs`

## 鍒濇鍙戠幇

### P1锛氳繍琛屾椂浠ｇ爜鐩存帴寮曠敤 `UnityEditor`

浠ヤ笅鏂囦欢浣嶄簬杩愯鏃朵唬鐮佺洰褰曪紝浣嗘枃浠堕《閮ㄧ洿鎺?`using UnityEditor`锛屽叾涓儴鍒嗕粎鍦ㄥ眬閮?`#if UNITY_EDITOR` 鍐呬娇鐢ㄣ€傝繖浼氬鍔?Player Build 缂栬瘧椋庨櫓锛?
- `Assets/Script/Tool/CustomSingleton.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
- `Assets/Script/OBJ/Card/CardCell.cs`
- `Assets/Script/System/StartupBootstrap.cs`
- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`

浼樺厛澶勭悊鏂瑰紡锛氭妸 `using UnityEditor` 鍖呰繘 `#if UNITY_EDITOR`锛屾垨鎶婄函 Editor 宸ュ叿绉诲埌 `Assets/Script/Editor`銆?
### P1锛氳皟璇?娴嬭瘯鑴氭湰娣峰湪杩愯鐩綍

- `Assets/Script/Tool/Test/TestMono.cs`
  - 琚?`GameManager.debug` 寮曠敤銆?  - 鍖呭惈 Odin 鎸夐挳銆丳roxima 瀛楁銆佹墜鍔?Save/Load銆丆oroutine 娴嬭瘯銆?  - 鏇村儚璋冭瘯闈㈡澘锛屼笉搴斾綔涓烘櫘閫氳繍琛屾椂浠ｇ爜闀挎湡瀛樺湪銆?- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`
  - 鍐呴儴鏄?Editor 鑿滃崟鐢熸垚娴嬭瘯瑙勫垯锛屼絾鏂囦欢鍦?runtime system 鐩綍锛屼笖鐩存帴 `using UnityEditor`銆?- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`
  - 澶ф绀轰緥绫诲凡娉ㄩ噴锛屽疄闄呭彧淇濈暀 `AudioSystemRunner`銆?  - 鏂囦欢鍚嶄笌鍐呭涓嶅尮閰嶏紝鍙媶鍑?`AudioSystemRunner.cs` 骞跺垹闄ょず渚嬫敞閲娿€?
### P2锛氱紪鐮佹崯鍧忕殑娉ㄩ噴鍜屾棩蹇?
澶ч噺 `閿熸枻鎷穈銆乣锟斤拷` 鍑虹幇鍦ㄦ敞閲婂拰 `Debug.Log` 鏂囨涓紝闆嗕腑鍦細

- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/System/AudioSystem/AudioSystem.cs`
- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`

浼樺厛澶勭悊鏂瑰紡锛氫笉鐚滄祴鍘熶腑鏂囧惈涔夛紱瀵规棩蹇楁敼涓虹ǔ瀹氳嫳鏂?缁撴瀯鍖栫煭鍙ワ紝瀵规棤浠峰€兼崯鍧忔敞閲婄洿鎺ュ垹闄ゃ€?
### P2锛氳８ `Debug.Log` 鍣煶鍋忓

杩愯鏃朵唬鐮佷腑瀛樺湪澶ч噺鏅€?`Debug.Log`锛屽叾涓笉灏戞槸鎶€鑳借Е鍙戙€丄I 鍐崇瓥銆佷笅娉ㄨ繃绋嬬殑楂橀鏃ュ織銆備唬琛ㄦ枃浠讹細

- `Assets/Script/System/AISystem/AISystem.cs`
- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`
- `Assets/Script/System/SkillSystem/DiceSkillLibrary.cs`
- `Assets/Script/System/BettingSystem/BettingSystem.cs`
- `Assets/Script/System/DataStream/DataStream.cs`

浼樺厛澶勭悊鏂瑰紡锛氱涓€杞彧娓呮槑鏄炬棤鎰忎箟鎴栦贡鐮佹棩蹇楋紱楂橀绯荤粺鏃ュ織鍚庣画鍐嶇粺涓€鎺ュ叆 `GameManager.IsDebugMode` 鎴?`GameOperation` debug 寮€鍏筹紝閬垮厤涓€娆℃敼鍔ㄨ繃澶с€?
### P3锛氳秴澶х被闇€瑕佸悗缁笓椤规媶鍒?
浠ヤ笅鏂囦欢琛屾暟杈冮珮锛屽睘浜庣淮鎶ゆ垚鏈棶棰橈紝浣嗘湰杞笉寤鸿鐩存帴澶ф媶锛?
- `Assets/Script/System/AISystem/AISystem.cs`锛氱害 3453 琛?- `Assets/Script/System/GameFlowController/GameFlow.cs`锛氱害 1969 琛?- `Assets/Script/System/DataStream/DataStream.cs`锛氱害 1903 琛?- `Assets/Script/OBJ/Character/CharacterAttribute.cs`锛氱害 1449 琛?- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`锛氱害 1188 琛?- `Assets/Script/System/SaveSystem/SaveSystemSever.cs`锛氱害 1178 琛?- `Assets/Script/Tool/CSharpExpand.cs`锛氱害 1046 琛?
寤鸿鍚庣画鍗曠嫭鎷嗚鍒掞細AI 鍐崇瓥銆佸瓨妗ｈ縼绉汇€佽鑹插睘鎬х姸鎬併€佹妧鑳藉簱娉ㄥ唽/鏁堟灉瀹炵幇鍒嗙銆?
## 娑夊強鏂囦欢

绗竴杞缓璁彧鏀逛互涓嬩綆椋庨櫓鏂囦欢锛?
- `Assets/Script/Tool/CustomSingleton.cs`
- `Assets/Script/Tool/CSharpExpand.cs`
- `Assets/Script/OBJ/CharacterTable/CharacterTable.cs`
- `Assets/Script/OBJ/Card/CardCell.cs`
- `Assets/Script/System/StartupBootstrap.cs`
- `Assets/Script/System/RuleModifier/RuleModifierTestDataGenerator.cs`
- `Assets/Script/System/AudioSystem/AudioSystemExample.cs`
- `Assets/Script/System/AudioSystem/AudioSystem.cs`
- `Assets/Script/System/SkillSystem/CharacterSkillLibrary.cs`
- `Assets/Script/System/SkillSystem/MagicCardLibrary.cs`

濡傜敤鎴峰笇鏈涙洿婵€杩涙竻鐞嗭紝鍐嶈璁烘槸鍚﹀鐞?`TestMono.cs` 涓?`GameManager.debug` 鐨勫紩鐢ㄥ叧绯汇€?
## 鏀瑰姩姝ラ

1. 澶囦唤鍗冲皢淇敼鐨勯噸瑕佷唬鐮佹枃浠讹紝澶囦唤鏀惧叆 `Assets/docs/backups`锛屼唬鐮佸唴瀹圭敤 Markdown 浠ｇ爜鍧椾繚瀛橈紝閬垮厤 Unity 缂栬瘧鑴氭湰鍓湰銆?2. 淇 runtime 鏂囦欢鐨?`UnityEditor` 寮曠敤锛?   - `using UnityEditor` 鍖呰繘 `#if UNITY_EDITOR`銆?   - 绾?Editor 鐢熸垚鍣ㄤ紭鍏堢Щ鍔ㄥ埌 `Assets/Script/Editor`锛屽悓姝ョЩ鍔?`.meta`锛屾垨鑷冲皯鏀逛负鍏ㄦ枃浠?`#if UNITY_EDITOR` 鍖呰９銆?3. 鎷嗗垎 `AudioSystemExample.cs`锛?   - 鏂板缓 `AudioSystemRunner.cs` 淇濆瓨瀹為檯杩愯绫汇€?   - 鍒犻櫎鎴栧綊妗ｅ凡娉ㄩ噴鐨勭ず渚嬬被銆?   - 淇濈暀 `.meta`/寮曠敤瀹夊叏锛岄伩鍏嶇牬鍧?`AudioSystem` 瀵?`AudioSystemRunner` 鐨勭紪璇戝紩鐢ㄣ€?4. 娓呯悊鏄庢樉涔辩爜鍜屾棤鎰忎箟鏃ュ織锛?   - `CharacterSkillLibrary.cs`銆乣MagicCardLibrary.cs` 涓彧鏀规棩蹇楀瓧绗︿覆鍜屾棤浠峰€兼敞閲婏紝涓嶆敼鎶€鑳芥暟鍊间笌瑙﹀彂閫昏緫銆?   - `AudioSystem.cs`銆乣CSharpExpand.cs` 涓垹闄ゆ垨鏀瑰啓鎹熷潖娉ㄩ噴銆?5. 鏆備笉鍋氬ぇ瑙勬ā鏍煎紡鍖栥€佸懡鍚嶉噸鏋勩€佺被鎷嗗垎銆侀€昏緫鏀瑰啓銆?6. 妫€鏌ョ浉鍏?Markdown 鏄惁闇€瑕佸悓姝ワ紱濡傛灉鍙仛瀹炵幇娓呯悊锛屾渶缁堣鏄庢棤闇€鏇存柊鐜╂硶/鏋舵瀯鏂囨。銆?7. 鍐欏叆浼氳瘽鎬荤粨鍒?`Assets/docs/sessions`銆?
## 楠岃瘉鏂规

浼樺厛鍋氶潤鎬佸拰鏈€灏忛獙璇侊細

- `rg -n "using UnityEditor" Assets/Script -g "*.cs"`锛氱‘璁?runtime 椤堕儴鐩存帴寮曠敤琚鐞嗐€?- `rg -n "閿熸枻鎷穦锟斤拷" Assets/Script -g "*.cs"`锛氱‘璁ゆ湰杞洰鏍囨枃浠朵贡鐮佹槑鏄惧噺灏戙€?- `rg -n "AudioSystemRunner|TestMono|RuleModifierTestDataGenerator" Assets ProjectSettings -g "*"`锛氱‘璁ゅ紩鐢ㄥ叧绯绘湭鏂€?- 鑻ユ湰鏈?Unity CLI 鍙敤锛岃繍琛屾渶灏忕紪璇?娴嬭瘯鍛戒护锛涘鏃犳硶杩愯锛岃鏄庡師鍥犲拰鍓╀綑椋庨櫓銆?
## 椋庨櫓鍜屽洖婊氭€濊矾

- 绉诲姩鑴氭湰鍙兘褰卞搷 Unity `.meta` GUID锛涘鏋滅Щ鍔ㄦ枃浠讹紝蹇呴』鍚屾绉诲姩 `.meta`锛屼紭鍏堜繚鐣?GUID銆?- 娓呯悊鏃ュ織涓嶅簲鏀瑰彉鐜╂硶閫昏緫锛涙湰杞伩鍏嶄慨鏀规潯浠躲€佹暟鍊笺€佷簨浠剁洃鍚拰鏁版嵁缁撴瀯銆?- `TestMono` 琚?`GameManager.debug` 寮曠敤锛屽垹闄ゅ墠蹇呴』纭鍦烘櫙/Prefab 寮曠敤鍜岃皟璇曞叆鍙ｉ渶姹傦紱鏈疆榛樿涓嶅垹銆?- 濡傚嚭鐜扮紪璇戦棶棰橈紝鎸夊浠芥仮澶嶅搴旀枃浠跺唴瀹广€?
## 绛夊緟纭

寤鸿鍏堟墽琛岀涓€杞綆椋庨櫓娓呯悊銆傝鐢ㄦ埛纭鍚庡啀瀹炴柦浠ｇ爜淇敼銆?
```
