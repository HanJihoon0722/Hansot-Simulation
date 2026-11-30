# 개발 일지 (DevLog)

> 커밋할 때마다 맨 위에 항목을 하나 추가한다. 최신 항목이 위에 온다.
> 항목 제목은 `날짜 커밋 첫 줄`이다. 커밋 해시는 커밋한 뒤에야 정해지므로 제목에 넣지 않는다.
> 내용은 **추가**, **변경**, **수정**(버그), **메모** 중 해당하는 것만 쓴다.

---

## 2026-11-30 [Art] 업소용 밥솥과 내솥, 중립 보정 LookDev 씬 추가

**추가**
- 업소용 밥솥 `SM_Equip_RiceCooker`. 사진에서는 모양만 가져오고 색과 재질은 아트 가이드 팔레트를 따랐다. 본체 3164, 뚜껑 2040, 내솥 3072 tris.
  - 뚜껑은 경첩을 축으로 열린다. Unity에서는 로컬 X -100도가 열린 상태다.
  - 내솥 `SM_Equip_RiceCooker_InnerPot`은 따로 꺼낼 수 있다. 꺼내서 물을 담을 때 쓴다. 원점이 바닥 중앙이다.
  - 원본은 `ArtSource/Blend/Equipment/SM_Equip_RiceCooker.blend`, 참고 사진은 `References/Real/Equipment/`.
- 아트 검수용 LookDev 씬과 에디터 메뉴 `Dosirak/Dev/Build LookDev Scene`, `Dosirak/Dev/Capture LookDev Shots`.
  - 공용 머티리얼(`Assets/07. Materials/Shared/`)과 VP_Global 볼륨을 만든다.
  - 보정 기준물로 18% 회색 구, 크롬 구, 24색 컬러 체커를 둔다. 보정용 머티리얼은 `Assets/07. Materials/Dev/`에 따로 둔다.
  - 고정 카메라 1인칭, 정면, 근접, 보정. 스크린샷은 `References/Tests/`.

**변경**
- URP 색 보정 모드를 LDR에서 HDR로 바꿨다. LDR에서는 톤매핑 전에 밝은 부분이 잘렸다.
- CLAUDE.md 6절에 사용자에게 보이는 글(답변, 진행 안내, 명령 설명 등)을 모두 한국어로 쓰는 규칙.

**메모**
- LookDev 조명은 에셋 검수용 중립 조명 6500K로 정했다. 회색 패치의 R-B 차이가 4000K에서 45, 5000K에서 24, 6500K에서 2였다. 가게 실제 조명 색은 가게 씬에서 따로 정한다.
- 밝기는 처음 값의 0.3배다. 컬러 체커 회색 6칸이 원래 값의 ±5 안으로 나온다. 이전에는 중간 회색(122)이 199로 나와 색이 바랬다.
- 방에 앞벽이 없어서 반사 프로브에 기본 하늘색이 찍혀 금속이 파랗게 보였다. 앞벽을 추가했다.
- 중립 조명에서는 스테인리스 몸통이 어두운 회색(약 95)으로 보인다. 헤어라인 질감과 주변 면의 거칠기를 맞추는 것이 다음 작업이다.
- 아트 가이드 검수 절차의 "기준 조명 프리셋" 문구는 아직 고치지 않았다.

---

## 2026-11-30 [Feat] 온도 유지 시간을 늘리고 씬 창에서 바구니, 트레이, 주걱을 실제 크기로 표시

**변경**
- 음식 온도는 조리 직후 1분 동안 유지되고, 그 뒤 약 20초에 걸쳐 완전히 식는다. 이전에는 20초 유지, 약 40초에 걸쳐 식었다. 플레이해 보니 20초는 너무 짧았다.
  - `ItemData` 기본값과 씬 빌더 값을 `holdSeconds` 60, `coolPerSecond` 0.05로 바꿨다. GDD와 Architecture.md의 수치도 고쳤다.

**수정**
- 씬 창에서 튀김 바구니, 워머 트레이, 주걱이 1m짜리 흰 상자로 보이던 문제. `Item`은 플레이를 시작해야 데이터대로 모양을 바꾸기 때문이었다. 씬 빌더가 만들 때 크기, 모양, 색, 충돌체를 미리 맞춘다.

**추가**
- 개발 일지 `Docs/DevLog.md`. 지난 커밋도 거슬러 올라가 정리했다.
- CLAUDE.md 7절에 커밋마다 개발 일지를 쓰는 규칙.

---

## 2026-11-30 [Feat] 손 동작을 좌클릭 기본으로 바꾸고 봉지, 튀김기 칸, 워머, 종이 박스, 주걱 추가 (f0d39ae)

**추가**
- 낱개 용기 `PieceContainer`. 가라아게 봉지, 튀김 바구니, 워머 트레이, 주걱이 쓴다.
- 튀김기 칸 `FryerSlot` 2개, 워머 칸 `WarmerSlot` 3개. 워머 안에서는 온도가 떨어지지 않는다.
- 열고 닫는 종이 박스 `CardboardBox`. 가라아게 봉지 4개가 2개씩 2층으로 들어 있다.
- 밥솥과 주걱. 주걱을 들어야 밥을 풀 수 있다.
- 인터페이스 `IPieceSource`. 1개 꺼내기와 되돌리기를 맡는다.
- 상태 없는 도우미 `ItemFactory`.

**변경**
- 손 동작을 좌클릭 기본으로 정리했다. 우클릭은 봉지, 바구니, 트레이를 통째로 다룰 때와 낱개를 봉지에 다시 넣을 때만 쓴다.
- 봉투를 든 채로 완성 음식, 수저, 물티슈를 담고 손님에게 건넬 수 있다.
- 바구니의 튀김을 워머로 전부 옮기면 바구니가 원래 튀김기 칸으로 돌아간다.
- 입력 액션 `Grab`을 `Hand`(좌클릭)와 `Whole`(우클릭)로 나눴다.
- `IGrabbable`, `Dispenser`, `Fryer`를 지웠다. 보울 더미와 봉투 더미는 `PieceDispenser`가 맡는다.
- GDD v0.9, Architecture.md v0.4.

**수정**
- 봉지에서 꺼낸 가라아게가 보이지 않던 문제. 봉지 안에서 숨긴 것을 꺼낼 때 다시 보이게 했다.
- 워머로 옮긴 직후 바구니가 제자리로 돌아가지 못하던 문제. 같은 프레임에서는 칸이 바구니를 아직 갖고 있다고 판단했다.

**메모**
- 중간에 "우클릭 통째로, 좌클릭 하나씩" 배치를 먼저 해 봤는데 우클릭이 헷갈려서 지금 규칙으로 바꿨다.

---

## 2026-11-30 [Docs] GDD v0.8 재료 단위, 손 동작, 밥, 보관, 단체 주문 두 종류와 커밋 태그 규칙 추가 (79312ce)

**추가**
- GDD에 재료 단위(1봉지 기준, 개수 단위), 익힘 3단계, 튀김기(바구니 2개), 슬라이서, 튀김 워머(3칸, 무한 보온), 볶음 팬과 보온기, 밥(포대, 쌀 틀, 주걱 횟수), 보관과 폐기, 정산 화면, 기구 성장 방식.
- 단체 주문 두 종류. 일반 단체 주문(영업 중, 직접 픽업)과 스토리 단체 주문(전용 날, 차량 납품, 피규어).
- CLAUDE.md에 커밋 메시지 태그 규칙 `[Feat]`, `[Art]`, `[Fix]`, `[Docs]`.

**변경**
- 알바는 포장 알바만 확정하고 나머지는 플레이하며 찾는 후보로 바꿨다.

---

## 2026-11-30 Add BMJUA dynamic TMP font as default and apply it to PoC HUD (da6faa8)

**추가**
- 배민 주아체 동적 TMP 폰트 에셋 `BMJUA_SDF.asset`. TMP 기본 폰트로 지정했다.
- TMP Essential Resources.

**변경**
- PoC HUD(IMGUI)가 같은 TTF를 쓴다.
- CLAUDE.md 6절에 폰트 규칙, Architecture.md에 폰트 절.

---

## 2026-11-28 Put player on Ignore Raycast layer so gaze ray skips own collider (177845d)

**수정**
- 재료에 시선을 두면 안내가 한 프레임 떴다가 사라지던 문제. 시선 레이가 플레이어 자신의 충돌체에 맞고 있었다.

---

## 2026-11-28 Add CLAUDE.md, Architecture doc and chicken mayo graybox PoC (2ce5e2c)

**추가**
- CLAUDE.md. 고정 스택, MCP 작업 방식, 폴더, 코드 규칙, 텍스트 규칙, Git 규칙.
- Docs/Architecture.md. 인터페이스, SO 데이터, 입력 액션 구조.
- 치킨마요 그레이박스 PoC. 튀기기, 자르기, 보울 담기, 포장, 손님 별점.
- PoC 데이터, 프리팹, 씬을 다시 만드는 에디터 메뉴.
- 기구와 상자 위 한글 이름표.

**변경**
- 플레이 진입 시 도메인 리로드를 껐다. 그래서 싱글톤과 정적 상태를 쓰지 않는다.

---

## 2026-11-28 Add square lunchbox compartment rules to GDD v0.5 (425f049)

**추가**
- GDD에 사각 도시락 칸 구성. 하단 밥과 메인, 상단 공통 반찬 4칸, 메뉴별 교체.

---

## 2026-11-28 Add GDD v0.4 and remove em dashes and middle dots from docs (d14123a)

**추가**
- 인터뷰를 거쳐 GDD v0.4 작성.

**변경**
- 문서에서 엠 대시와 가운뎃점을 지웠다.

---

## 2026-11-28 Set up Git LFS and fill art style guide draft (51f21a2)

**추가**
- Git LFS 설정. 모델, 이미지, 오디오, 폰트를 LFS로 관리한다.
- `ArtSource/` 폴더. Assets 밖에 원본 3D 파일을 둔다.
- 아트 스타일 가이드 초안 v0.1.

---

## 2026-11-28 Add project folder layout, art guide draft and references (aec693c)

**추가**
- Assets 번호 폴더 `01. Scripts` ~ `09. ThirdParty`.
- `Docs/`와 `References/`. 레퍼런스 사진의 개인정보는 모자이크했다.

---

## 2026-11-27 프로젝트 기본 세팅 (483df93 ~ a2bce43)

**추가**
- URP Unity 프로젝트, .gitignore.
- 프로젝트 전용 스킬 (blender 스킬 모음, ponytail, find-skills). 스킬은 `.claude/skills`에만 둔다.
- Unity 6000.5.6f1로 올리고 MCP for Unity 패키지를 넣었다.
