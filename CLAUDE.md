# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## 프로젝트

**데굴데굴 감자밭**: 폰 브라우저에서 감자·고구마를 꾸며 보내면, PC 전시 화면(유니티)의 밭에서 솟아올라 돌아다니는 포트폴리오용 전시 프로그램이다.

```
폰 브라우저 ──POST /drawings──▶ server/ (Node) ◀──GET /drawings 주기적 조회── 유니티 MainScene
```

유니티 프로젝트는 저장소 루트에 있다(`Assets/`, `Packages/`, `ProjectSettings/`).

## 명령

```bash
npm start --prefix server      # 서버 + 모바일 페이지 (http://localhost:3000, 폰용 주소도 출력됨)
npm test --prefix server       # 서버 테스트
node --test --test-name-pattern="퇴장" server/server.test.js   # 이름으로 테스트 하나만
```

- 환경 변수: `PORT`, `HOST`, `DATA_DIR`(그림 저장 위치, 기본 `server/data`), `ADMIN_KEY`(`npm start`가 `server/.env`에서 읽음. 없으면 삭제 기능이 꺼진다).
- 배포는 OCI의 Ubuntu 서버에 `server/deploy.sh`로 한다. 순서는 파일 맨 위에 있고, 다시 실행하면 업데이트가 된다. 관리자 키는 서버의 `/etc/ddaegul-farm.env`에 따로 있다.
- 유니티는 6000.7.0f1 에디터로 연다. 빌드 스크립트와 유니티 테스트는 아직 없다.

## 여러 파일을 함께 봐야 알 수 있는 것

**서버 목록이 화면의 기준이다.** `GET /drawings`는 "새 그림"이 아니라 "지금 화면에 있어야 할 작물 전체"(최대 30개, 오래된 순)를 준다. 유니티는 이 목록과 화면을 비교해 새 id는 등장, 없어진 id는 퇴장시킨다. 퇴장·삭제·재시작 복원이 모두 이 비교 하나로 처리되므로 별도 이벤트 API가 필요 없다.

- 응답이 `{"items":[…]}`인 이유는 `JsonUtility`가 최상위 배열을 읽지 못해서다.
- `id`는 밀리초 시각이라 `int`에 들어가지 않는다. C#에서는 `long`으로 받는다.
- 30개를 넘으면 가장 오래된 파일이 `DATA_DIR/old/`로 옮겨진다. 관리자 삭제는 파일까지 지운다.

**작물 크기는 세 곳이 맞물려 있다.** 하나를 바꾸면 나머지도 함께 바꾼다.

| 위치 | 값 |
|---|---|
| `server/public/index.html` | `VIEW`의 폭·높이 × `SCALE`(5) = 보내는 PNG 크기 |
| `server/server.js` | `SIZE` = 같은 크기. 다르면 400으로 거절 |
| 유니티 | Pixels Per Unit 500, 프리팹 `Body`의 높이(감자 0.57, 고구마 0.47) |

**모바일 페이지는 `index.html` 한 파일이다.** 그림은 픽셀이 아니라 선 목록(`strokes`)으로 보관하고 되돌릴 때 다시 그린다. 목록의 `null`은 초기화를 뜻해서 초기화도 되돌릴 수 있다. 화면 전환은 주소의 `#`로 하므로 폰의 뒤로 가기가 그대로 동작한다.

**전송 제한은 IP별이 아니라 전체 합산이다.** 전시장 와이파이와 통신사망에서는 여러 관람객이 IP 하나를 같이 쓴다.

## 유니티 화면 (`Assets/01_Scenes/MainScene.unity`)

1920×1080 설계 기준이며 100px = 1유닛, 화면 중앙이 원점이다.

- 작물 프리팹의 루트는 **땅에 닿는 지점**이다. 이동과 크기는 루트에, 회전(굴리기)은 자식 `Body`에만 준다.
- 앞뒤 순서: `SortingGroup.sortingOrder = -y × 100`. 배경은 -1000 ~ -980.
- 아래쪽일수록 크게: `크기 = 0.27 - 0.175 × y`
- 좌우 벽 x = ±9.44, 밭 y = -5.4 ~ 0.2
- 런타임에 받은 그림은 밉맵을 켠 `Texture2D`로 읽는다. 원본보다 훨씬 작게 표시돼서 끄면 테두리가 거칠다.
- 서버 통신은 `Assets/02_Scripts/Network/FarmServer.cs` 하나가 맡는다. 1초마다 목록을 받아 작물을 만들고 없앤다. 삭제용 관리자 키는 프로젝트 폴더(빌드는 실행 파일 옆)의 `admin-key.txt`에서 읽으며 git에서 제외돼 있다.
- `Crops` 아래 작물은 배치 예시다. QR 그림은 `Assets/03_Resources/UI/Qr.png`(https://farm.lhsdev.info)이고, 주소가 바뀌면 farm-art 스킬의 `art.py`에 있는 `QR` 값을 바꿔 다시 만든다.

## 정해진 동작

화면 설계서가 저장소에 없으므로 요지를 적어 둔다.

- 등장: 흙이 튀며 땅에서 솟아오른 뒤 돌아다닌다.
- 이동: 좌우로 움직이고 끝에서 방향을 바꾼다. 작물끼리는 그냥 지나간다.
- 터치: 누른 지점의 반대쪽으로 굴러가고, 멈추면 다시 돌아다닌다. 벽에 부딪히면 튕겨 나온다.
- 구름은 천천히 움직이고, 타이틀과 QR은 항상 맨 위에 있다.
- 부적절한 그림은 운영자가 키보드로 삭제한다(`DELETE /drawings/<id>`).

## 작업 규칙

- 유니티 동작 로직은 사용자가 직접 작성한다. 요청받지 않으면 런타임 스크립트나 충돌체를 추가하지 않는다.
- 씬과 프리팹은 YAML을 직접 고치지 않고 열려 있는 에디터로 수정한다.
- 서버와 모바일 페이지는 외부 패키지 없이 유지한다.
- 커밋 제목은 `feat:`, `fix:`, `design:` 같은 키워드로 시작하고 한국어로 쓴다. 화면·이미지 작업은 `design`.
