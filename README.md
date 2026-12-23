# 데굴데굴 감자밭

폰으로 감자, 고구마, 당근을 꾸며 보내면 전시 화면의 3D 밭에서 솟아올라 돌아다니는 참여형 전시 프로그램입니다.
화면 속 작물을 터치하면 데굴데굴 굴러가고, 빈 땅을 누르면 빛이 퍼지며 꽃이 핍니다. 밭은 낮에서 노을, 밤으로 천천히 바뀌고 밤에는 작물이 등불처럼 흙을 비춥니다.

![전시 화면 녹화](docs/demo.webp)

<p>
  <img src="docs/mobile-pick.png" width="240" alt="작물 고르기">
  <img src="docs/mobile-draw.png" width="240" alt="꾸미기">
  <img src="docs/mobile-sent.png" width="240" alt="전송 완료">
</p>

## 흐름

1. 전시 화면의 QR로 모바일 웹에 접속
2. 감자, 고구마, 당근 중 하나를 고르고 펜과 도장으로 꾸미기
3. 보내면 서버에 저장되고, 전시 화면이 1초 안에 가져감
4. 폰에서 그린 그림이 점토 같은 3D 작물에 입혀지고, 빛기둥이 내려오며 앞쪽 빈자리에서 솟아오름. 카메라도 잠깐 다가감. 몇 초 동안 "방금 도착!" 말풍선과 반짝임으로 내 작물을 찾기 쉽게 표시
5. 한산한 곳을 찾아 밭을 뒤뚱뒤뚱 돌아다니다가 가끔 멈춰 서거나 깡충 뜀. 그림이 보이도록 늘 앞을 봄
6. 터치하면 누른 곳의 반대쪽으로 데굴데굴 구름. 다른 작물에 부딪히면 함께 구르고, 화면 끝에서는 찌그러지며 튕겨 나옴. 멈추면 폴짝 일어남
7. 화면 어디를 눌러도 빛 물결과 음이 울림. 왼쪽은 낮은 음, 오른쪽은 높은 음
8. 4분 주기로 낮 → 노을 → 밤. 해가 지면 달과 별이 뜨고, 헛간에 불이 켜지고, 떠다니던 빛이 반딧불이가 되며, 작물이 발밑의 흙을 비춤

| 낮 | 밤 |
|---|---|
| ![낮](docs/screen.png) | ![밤](docs/night.png) |

## 구성

```
폰 브라우저 ──POST /drawings──▶ server/ (Node.js) ◀──GET /drawings (1초마다)── 전시 화면 (Unity)
```

| 위치 | 내용 |
|---|---|
| `Assets/`, `Packages/`, `ProjectSettings/` | 전시 화면 (Unity 6000.7, URP 3D, 1920×1080. 실시간 그림자, 물리, 피사계 심도와 블룸 후처리) |
| `Assets/02_Scripts/Editor/FarmModels.cs` | 작물과 배경 모델, 점토·흙 질감을 코드로 만드는 에디터 도구. 작물은 모바일 화면의 외곽선을 그대로 부풀려 만듭니다. |
| `.claude/skills/farm-art/` | 화면 그림(`art.py`, SVG)과 효과음·배경음(`sound.py`, 합성)을 코드로 만드는 스크립트 |
| `server/server.js` | 그림 저장과 목록 제공 (Node.js, 외부 패키지 없음) |
| `server/public/index.html` | 모바일 꾸미기 화면 (HTML Canvas, 한 파일) |
| `server/deploy.sh` | Ubuntu 서버 배포 (Caddy로 HTTPS, systemd로 상시 실행) |
| `docs/wireframe.html` | 화면 설계서 (모바일 3장, 전시 화면 1장). 내려받아 브라우저로 엽니다. 제목은 예전 이름인 "구황작물 꾸미기"입니다. |
| `docs/*.png`, `docs/demo.webp` | 이 문서의 스크린샷과 녹화 |

### 화면과 서버를 맞추는 방법

`GET /drawings`는 새 그림이 아니라 **지금 화면에 있어야 할 작물 전체**(최대 30개, 오래된 순)를 돌려줍니다.
전시 화면은 이 목록을 1초마다 받아 지금 화면과 비교하고, 새 id는 등장시키고 없어진 id는 퇴장시킵니다.

30개를 넘어 가장 오래된 작물이 빠질 때, 운영자가 작물을 지울 때, 프로그램을 다시 켜서 작물을 되살릴 때 모두 이 비교 하나로 처리됩니다.
그래서 WebSocket 같은 실시간 연결이나 별도의 이벤트 API가 없습니다.

| 요청 | 설명 |
|---|---|
| `POST /drawings?crop=potato` | 본문은 PNG. 감자 725×600, 고구마(`sweetpotato`) 1160×490, 당근(`carrot`) 600×850, 300KB 이하 |
| `GET /drawings` | `{"items":[{"id":…,"crop":"potato"}]}` |
| `GET /drawings/<id>.png` | 작물 그림 |
| `DELETE /drawings/<id>` | 운영자 삭제. `x-admin-key` 헤더 필요 |

전송은 1분에 30장까지입니다. 전시장 와이파이에서는 여러 관람객이 IP 하나를 같이 쓰므로 IP별이 아니라 전체 합계로 셉니다.

## 실행 방법

### 서버

Node.js 22.9 이상이 필요합니다.

```bash
npm start --prefix server   # 이 PC와 같은 공유기의 폰에서 열 주소를 출력
npm test --prefix server
```

| 환경 변수 | 내용 |
|---|---|
| `ADMIN_KEY` | 운영자 삭제 키. `server/.env`에 `ADMIN_KEY=…`로 적으면 `npm start`가 읽습니다. 없으면 삭제가 꺼집니다. |
| `PORT`, `HOST` | 기본 3000번, 모든 주소 |
| `DATA_DIR` | 그림 저장 위치. 기본 `server/data`, 퇴장한 그림은 그 아래 `old/` |

### 전시 화면

1. Unity 6000.7.0f1로 저장소 루트를 열고 `Assets/01_Scenes/MainScene.unity`를 엽니다.
2. `FarmServer` 오브젝트의 Server Url을 확인합니다. 기본값은 배포한 서버(`https://farm.lhsdev.info`)이고, 내 PC의 서버를 쓰려면 `http://localhost:3000`으로 바꿉니다. http 주소는 localhost만 쓸 수 있습니다.
3. 운영자 삭제를 쓰려면 서버의 관리자 키를 프로젝트 폴더(빌드에서는 실행 파일 옆)의 `admin-key.txt`에 넣습니다. 이 파일은 git에 올라가지 않습니다.

| 입력 | 동작 |
|---|---|
| 터치, 클릭 | 작물은 누른 곳의 반대쪽으로 굴러가고, 빈 땅에는 꽃이 핌 |
| Ctrl + 클릭 | 그 작물 삭제 |
| Delete | 가장 최근에 올라온 작물 삭제 |
| F1 | 운영자 상태 표시(서버 연결, 작물 수, 삭제 키, fps)와 마우스 커서 켜고 끄기 |

`DayCycle` 오브젝트의 Time을 옮기면 그 시간대를 바로 볼 수 있습니다(0.5 노을, 0.7 밤).
모델은 메뉴 Tools > 감자밭에서 다시 만들 수 있습니다. 배경을 다시 만들면 씬의 `World`가 새것으로 바뀝니다.

### 전시용 빌드

File > Build Profiles에서 Windows로 빌드합니다. 전체 화면으로 켜지고, 커서는 F1을 누를 때만 보이며, 다른 창을 눌러도 멈추지 않고, 켜져 있는 동안 모니터가 꺼지지 않습니다.
빌드 폴더의 실행 파일 옆에 `admin-key.txt`를 두고, 끌 때는 Alt+F4를 누릅니다. PC를 켤 때 자동으로 실행하려면 실행 파일의 바로 가기를 `shell:startup` 폴더에 넣습니다.

### 배포

새 Ubuntu 서버에서 [`server/deploy.sh`](server/deploy.sh)를 실행합니다. 미리 할 일(포트 열기, DNS)은 파일 맨 위에 있고, 다시 실행하면 업데이트됩니다.

```bash
ssh ubuntu@<IP> "mkdir -p farm"
scp -r server/server.js server/package.json server/public server/deploy.sh ubuntu@<IP>:farm/
ssh ubuntu@<IP> "sudo bash farm/deploy.sh <도메인>"
```
