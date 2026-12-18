---
name: unity-screen
description: 열려 있는 유니티 에디터에서 MainScene 화면을 배치·수정하고 1920×1080으로 캡처해 확인한다. 작물·구름·타이틀·QR 위치나 크기 변경, 프리팹 모양 수정, "화면 보여줘", "캡처해줘", 유니티 화면이 설계와 맞는지 확인할 때 사용한다. 화면만 다루며 동작 로직은 만들지 않는다.
---

# 유니티 화면 수정과 캡처

에디터는 Unity MCP의 `Unity_RunCommand`로 조작한다. 도구가 없거나 연결되지 않으면 씬 파일을 직접 고치지 말고 사용자에게 에디터 연결을 요청한다. 열려 있는 에디터는 파일 변경을 모르고 덮어쓸 수 있다.

## 순서

1. **상태 확인.** 활성 씬이 `Assets/01_Scenes/MainScene.unity`인지, `isDirty`와 플레이 모드가 아닌지 본다. 저장하지 않은 변경이 있으면 사용자가 작업 중인 것이므로 저장하기 전에 물어본다.
2. **수정.** 기존 오브젝트는 `result.RegisterObjectModification(obj)` 뒤에 바꾼다. 그래야 사용자가 Ctrl+Z로 되돌릴 수 있다. 여러 작물에 공통인 변경은 씬이 아니라 `Assets/04_Prefabs`의 프리팹에 한다(`PrefabUtility.LoadPrefabContents` → `SaveAsPrefabAsset` → `UnloadPrefabContents`).
3. **저장.** `EditorSceneManager.MarkSceneDirty` 후 `SaveScene`.
4. **캡처.** [capture.cs](capture.cs) 내용을 그대로 `Unity_RunCommand`의 `Code`로 넘긴다. `Temp/screen.png`(git 제외)가 생기면 Read로 열어 눈으로 확인한다.
5. **콘솔 확인.** `Unity_GetConsoleLogs`로 오류와 경고를 본다.

`Unity_Camera_Capture`는 화면 위에 겹치는 UI(타이틀, QR)를 찍지 못한다. `capture.cs`는 잠깐 UI를 카메라에 붙여 찍고 원래대로 돌려놓으며 씬을 바꾸지 않는다.

## 좌표

설계 좌표(1920×1080, 왼쪽 위 원점)를 월드 좌표로 바꾸는 식:

```csharp
static Vector3 W(float px, float py) => new Vector3((px - 960f) / 100f, (540f - py) / 100f, 0f);
```

작물의 `(px, py)`에는 그림 중심이 아니라 **땅에 닿는 지점**을 넣는다. 나머지 배치 규칙(정렬 순서, 크기 식, 벽)은 CLAUDE.md의 "유니티 화면"에 있다.

## 자주 걸리는 것

- 클래스는 `internal class CommandScript : IRunCommand`여야 한다.
- `Image`는 `UnityEngine.UI.Image`로 끝까지 적는다. 실행 환경의 네임스페이스와 이름이 겹쳐 컴파일되지 않는다.
- `FindFirstObjectByType`은 6000.7에서 사용 중단됐다. `FindAnyObjectByType`이나 `GameObject.Find`를 쓴다.
- UI 그림은 `raycastTarget = false`로 둔다. 작물 터치를 가로채지 않게 하기 위해서다.
- `Crops` 아래 배치 예시는 꺼져 있다. 켜 두면 실행 중에 실제 작물처럼 움직인다. 예시로 찍을 때는 같은 명령 안에서 켜고 찍은 뒤 다시 끈다.
- `System.Reflection`은 쓸 수 없다. private 필드는 건드리지 말고 public 필드나 메서드로 시험한다.
- 플레이 모드의 움직임(등장, 굴러가기, 퇴장)은 명령 사이가 몇 초씩 걸려 놓치기 쉽다. `Time.timeScale`을 0.05~0.15로 낮추고 찍은 뒤 1로 되돌린다.
- 에디터 모드 캡처는 항상 낮이다. 시간대 색은 실행 중에 만들어진다. 노을·밤은 플레이 모드에서 `DayCycle`의 `cycleSeconds`를 아주 크게 해 시간을 멈추고 `time`을 0.5(노을)나 0.7(밤)로 옮긴 뒤 찍는다.
- 에디터 창에 포커스가 없으면 `InputSystem.QueueStateEvent` 같은 가짜 입력이 플레이 모드에 닿지 않는다. 터치 효과는 `record.cs`의 `Touch`처럼 같은 프리팹을 직접 만들어 확인하고, 실제 클릭은 사용자에게 부탁한다.

## 녹화 (README GIF)

1. `farm-server` 스킬로 시험 서버를 켜고 플레이 모드에서 `serverUrl`을 바꾼다. 처음 받은 작물의 말풍선이 사라지도록 15초쯤 기다린다.
2. 새 작물 하나를 curl로 보낸 직후 [record.cs](record.cs)를 `Code`로 넘긴다. `Touches`의 지점은 그때 작물 위치를 보고 고친다.
3. `Temp/gif/done.txt`가 생기면 프레임을 묶는다. 720px, 128색이면 6MB쯤이다.

```bash
python -X utf8 -c "
from PIL import Image; import glob
fs=[Image.open(f).convert('RGB').resize((720,405), Image.LANCZOS).quantize(128, dither=Image.Dither.NONE) for f in sorted(glob.glob('Temp/gif/f_*.jpg'))]
fs[0].save('docs/demo.gif', save_all=True, append_images=fs[1:], duration=83, loop=0, optimize=True)"
```
