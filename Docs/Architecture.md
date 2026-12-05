# 코드 구조 (Architecture)

> 상태: v0.21. 오른쪽 음식 상태 패널과 아래 안내 글줄을 조준점 오른쪽의 설명 패널(`InfoPanel`)로 합쳤다. 대상은 새 인터페이스 `IInfoSource`로 자기 설명(`InfoSheet`)을 채우고, 조작 안내는 `PlayerInteractor.Hints`(`ActionHint`)로 받는다. `IContentsLabel`은 `IInfoSource`로 대신해 지웠다. `ItemData.needsFridge`(눈송이 표시)를 넣었다. PC는 화면 쪽으로 확대한 뒤 부팅을 거쳐 바탕화면(`PcDesktop`)이 뜨고, 앱 둘(재료 주문, 상점)에서 산다. v0.20에서 택배 상자를 코드로 만드는 `BoxModel`(크라프트 골판지, 위 이음매 테이프, 취급주의 인쇄)로 바꾸고, 상자 면의 아이콘을 빼고 새 인터페이스 `IContentsLabel`로 내용물을 오른쪽 패널에 보인다. 봉지 상자 날개는 이즈인으로 열린다. v0.19에서 쓰레기와 쓰레기통(`TrashBin`)을 넣었다. 다 빈 봉지는 `PieceContainer.emptyResult`로 바뀌고(`Item.ReplaceWith`), 하나만 드는 물건은 `Item.single`로 표시해 `PlayerInteractor`가 `OilCan`을 직접 보지 않는다. 바구니 드는 기울기(`holdPitch`)와 내려놓는 방향(`placeYaw`)을 넣었다. 새 인터페이스와 SO 종류는 없다. v0.18에서 새 인터페이스 `IMachineInput`(기계 투입구)을 넣었다. 치킨 슬라이서는 왼쪽 클릭으로 넣고 오른쪽 클릭으로 다시 꺼내며, 워머 칸 미리보기도 이 인터페이스로 옮겨 `PlayerInteractor`가 `WarmerSlot`을 직접 보지 않는다. 튀김 게이지는 내린 바구니(`FryerSlot.Basket`)도 보이고 개수는 뺐다. v0.17에서 `ItemData.icon`, `CookProfileData.gaugeSeconds`, 바구니 천천히 내리기(`FryerSlot.lowerSeconds`), 워머 칸 미리보기와 왼쪽 클릭 넣기, 튀김 진행 게이지를 넣었다. 새 인터페이스와 SO 종류는 없다. v0.16에서 워머가 밧드를 받아 천천히 데우고, 다 식은 음식이 얼어붙는 `Item.Frozen`과 오른쪽 음식 상태 패널(`FoodStatusPanel`)을 넣었다. 새 인터페이스와 SO 종류는 없다. v0.15에서 밧드의 썬 치킨을 낱개 조각 더미로 보이는 `PiecePile`과, `Item`의 충돌 상자 고정(`keepBox`)과 드는 자세(`holdOffset`, `holdYaw`)를 넣었다. 새 인터페이스와 SO 종류는 없다. v0.14에서 튀김기 기름(`FryerOil`, `FryerValve`)과 식용유 통(`OilCan`)을 넣었다. 새 인터페이스와 SO 종류는 없다. v0.13에서 치킨 슬라이서 기계(`ChickenSlicer`)와 공용 밧드를 넣었다. v0.12에서 `PieceContainer`에 흩어 담기(`scatter`, `scatterHeight`, `randomYaw`, `tilt`)와 용기 안 크기(`pieceScale`)를 넣었다. v0.11에서 튀김류 공통 구조(`ItemData` 메시 변형, `CookProfileData` 단계별 머티리얼)를 넣었다.
> 새 인터페이스나 SO 종류를 추가할 때는 이 문서를 먼저 고치고 사용자에게 알린다.

---

## 1. 원칙

- 지금 필요한 추상화만 만든다. 치킨마요 한 그릇에 필요 없는 구조는 넣지 않는다.
- 데이터(SO)와 동작(MonoBehaviour)을 나눈다. 새 재료와 새 메뉴는 코드 수정 없이 SO 추가로 늘어나는 것이 목표다.
- 수치는 SO나 인스펙터 값으로 뺀다.
- 입력은 Input System 액션으로만 받는다. 한 액션에는 한 종류의 행동만 맡긴다.
- 싱글톤과 정적(static) 상태를 쓰지 않는다. 다른 오브젝트가 필요하면 인스펙터 참조로 연결한다. 정적 메서드는 상태가 없으면 써도 된다.
  - 이유. 플레이 진입 시 도메인 리로드를 꺼 두었다(아래 9절). 이 설정에서는 정적 필드가 플레이를 껐다 켜도 초기화되지 않아 이전 플레이의 값이 남는다.

---

## 2. 네임스페이스와 폴더

| 네임스페이스 | 폴더 | 내용 |
|---|---|---|
| `Dosirak.Interaction` | `Assets/01. Scripts/Interaction/` | 상호작용 인터페이스 |
| `Dosirak.Data` | `Assets/01. Scripts/Data/` | SO 정의 클래스 |
| `Dosirak.Cooking` | `Assets/01. Scripts/Cooking/` | 물건(Item), 기구(튀김기, 슬라이서, 디스펜서), 용기(보울, 봉투) |
| `Dosirak.Orders` | `Assets/01. Scripts/Orders/` | 손님, 만족도 평가 |
| `Dosirak.Player` | `Assets/01. Scripts/Player/` | 1인칭 이동(걷기, 달리기, 점프, 앉기), 시선 레이캐스트, 손에 들기, 내려놓기 미리보기, 기구 옮기기와 바닥, 벽 그리드 표시, 조준점과 안내 문구 HUD |
| `Dosirak.Placement` | `Assets/01. Scripts/Placement/` | 물건을 놓는 면, 옮길 수 있는 기구 표시 |
| `Dosirak.Shop` | `Assets/01. Scripts/Shop/` | 돈, PC 구매 창, 택배 존과 택배 상자 |
| `Dosirak.PoC` | `Assets/01. Scripts/PoC/` | PoC 전용 임시 코드 (IMGUI HUD) |
| `Dosirak.EditorTools` | `Assets/01. Scripts/Editor/` | 데이터, 프리팹, 씬 생성 메뉴 |

- SO 에셋은 `Assets/02. Data/` 아래에 둔다. PoC 데이터는 `Assets/02. Data/PoC/`.
- 입력 액션 에셋은 `Assets/02. Data/Input/PlayerControls.inputactions`.

---

## 3. 인터페이스

| 이름 | 역할 | 구현 |
|---|---|---|
| `IPieceSource` | 왼쪽 클릭으로 1개를 꺼내 준다. 다음에 나올 종류(`NextKind`)를 알려 주고, 도구가 필요하면 도구를 확인한다. 꺼낸 것을 다시 받는 것(`CanReturn`, `Return`)도 맡는다 | `PieceContainer`, `PieceDispenser`(지단 통, 뚜껑 더미, 보울 더미, 봉투 더미, 밥솥 등), `Slicer`(완료된 것) |
| `IItemReceiver` | 손에 든 물건이나 낱개를 받을 수 있는지 판정하고 받는다 | `PieceContainer`, `FryerSlot`, `WarmerSlot`, `CardboardBox`(봉지), `Slicer`, `ChickenSlicer`(밧드, 치킨), `BowlContainer`, `BagContainer`, `Customer`, `TrashBin`(쓰레기, 음식 낱개) |
| `IMachineInput` | `IItemReceiver`를 넓힌 기계 투입구. 손에 든 것을 왼쪽 클릭으로 넣고(낱개와 통째로 든 용기 모두), 넣은 것을 오른쪽 클릭으로 다시 꺼낸다(`CanUnload`, `Unload`). 넣기 전 미리보기 자리(`TryGetPreviewPose`)를 알려 준다 | `ChickenSlicer`(치킨 꺼내기, 미리보기 없음), `WarmerSlot`(미리보기, 밧드는 직접 집으므로 꺼내기 없음) |
| `IInfoSource` | 조준하면 설명 패널(`InfoPanel`)에 보일 내용을 `Describe(InfoSheet)`로 채운다. 이름, 눈송이, 내용물 줄, 메모, 게이지, 체온계 중 필요한 것만 넣는다. `CoversHeldItems`가 참이면 자기 아래에 든 물건을 조준해도 자기가 설명한다 | `Item`(이름, 담긴 것, 온도, 익힘), `FryerSlot`(튀김기 바구니, 튀김 정도 게이지. `CoversHeldItems`), `CardboardBox`, `DeliveryBox`, `ChickenSlicer`, `WarmerSlot`(빈 칸), `FryerOil`(튀김기, 기름), `NameLabel`(이름만) |
| `IInteractable` | E 키로 기구를 조작한다. 프롬프트 문구(`UseLabel`)를 가진다. 문구가 비어 있으면 지금은 조작할 수 없다 | `FryerSlot`(바구니 내리기와 올리기), `FryerValve`(배유 밸브 열기와 닫기), `ChickenSlicer`(슬라이서 켜기), `CardboardBox`(상자 열기와 닫기), `ShopTerminal`(구매 창 열기), `DeliveryBox`(상자 풀기) |

- v0.4에서 `IGrabbable`을 지웠다. 손 동작이 왼쪽 클릭 기본으로 바뀌면서, 놓여 있는 물건을 드는 일은 `Item`을 직접 보고 처리하면 충분해졌다. 보울 더미, 봉투 더미도 왼쪽 클릭으로 1개씩 꺼내므로 `PieceDispenser`가 맡는다. 예전 `Dispenser`도 지웠다.
- 새 물건을 만들고 낱개를 채우는 일은 상태가 없는 정적 도우미 `ItemFactory.Create`가 맡는다 (`PieceDispenser`, `CardboardBox`가 쓴다).
- "밥은 반찬 칸에 들어가지 않는다" 같은 규칙은 `IItemReceiver.CanReceive`에서 처리한다.

---

## 4. SO 데이터

| 이름 | 담는 값 |
|---|---|
| `ItemData` | 이름, 메시, 메시 변형 목록(`meshVariants`), 크기, 색, 머티리얼 목록(`materials`), 온도 사용 여부, 조리 직후 뜨거운지, 온도 유지 시간과 식는 속도, 조리 프로필, 슬라이스 결과, 1봉지 개수(`perBag`), 설명 패널 아이콘(`icon`), 냉장 보관 표시(`needsFridge`, 패널 눈송이) |
| `CookProfileData` | 적당함 시작 시간, 탐 시작 시간, 익힘 단계별 머티리얼 3개(덜 익음, 잘 익음, 탐), 머티리얼이 없을 때 쓰는 단계별 색 3개, 단계가 바뀔 때 섞는 시간(`blendSeconds`), 튀김 진행 게이지가 가득 차는 시간(`gaugeSeconds`) |
| `MenuData` | 메뉴 이름, 담는 순서, 포장 구성(물건과 개수) |

- 뼈대의 `IngredientData`는 `ItemData`로 바꿨다. 수저, 물티슈, 뚜껑, 용기도 같은 구조로 다루기 때문이다.
- 봉지, 튀김 바구니, 워머 트레이, 주걱도 `ItemData`를 가진 `Item`이다. 낱개를 담는 기능은 `PieceContainer` 컴포넌트가 맡는다.
- 튀김류는 모두 같은 구조를 쓴다. 튀김 종류마다 `ItemData` 하나와 `CookProfileData` 하나(`CP_Karaage`, 나중에 `CP_Donkatsu`, `CP_Shrimp` 등)를 만든다. 모델은 `meshVariants`에, 익힘 단계별 머티리얼은 프로필에 넣는다. 코드는 바꾸지 않는다.
- `meshVariants`가 비어 있지 않으면 물건을 만들 때마다(봉지에서 꺼낼 때 포함) 그중 하나를 무작위로 고른다. 비어 있으면 `mesh`를 쓴다. 튀김이 아닌 물건도 쓸 수 있다.
- 모델을 실제 크기(m)로 만든 물건은 `scale`을 (1, 1, 1)로 둔다.
- `materials`가 비어 있지 않으면 프리팹 머티리얼 대신 그 머티리얼들을 서브메시 순서대로 쓰고 `color`는 쓰지 않는다. 인쇄 면과 투명 창이 함께 있는 가라아게 봉지처럼 머티리얼이 둘 이상인 모델에 쓴다.
- 튀김 바구니와 워머 트레이의 최대량은 담긴 재료의 `perBag`이다. 그래서 어떤 튀김이든 "최대 1봉지"가 데이터로 맞춰진다.
- 메뉴에 재료가 몇 개 들어가는지는 지금 `MenuData.steps`에 같은 재료를 여러 번 넣어 표현한다. 개수가 2개 이상인 메뉴를 만들 때 개수 필드로 바꾼다.
- 냉장 보관 여부, 사각 도시락 칸 종류는 해당 기능을 만들 때 추가한다.

---

## 5. 런타임 상태

- `Item`이 익힘 시간(`CookSeconds`)과 온도(`Temperature`, 0~1)를 가진다.
- 슬라이스처럼 종류가 바뀌어도(`ChangeData`) 익힘과 온도는 유지된다. 조리 프로필도 새 종류에 프로필이 없으면 그대로 남아, 썬 치킨도 같은 익힘 머티리얼을 쓴다.
- 프로필이 있는 물건의 `materials`가 2개 이상이면, 익힘 머티리얼은 첫 서브메시(튀김옷)에만 쓰고 나머지 서브메시는 `materials`를 그대로 쓴다. 썬 치킨은 튀김옷이 익힘 색을 따르고 속살 단면은 늘 같은 머티리얼이다.
- 익힘 색은 단계 안에서는 그대로이고, 단계가 바뀌는 순간 `blendSeconds`(0.3초) 동안 이전 단계 머티리얼에서 새 단계 머티리얼로 섞어 바뀐다. 서서히 바뀌면 겉모습으로 익은 때를 알 수 없기 때문이다. 섞는 동안만 머티리얼 인스턴스를 쓰고, 끝나면 공유 머티리얼로 돌아간다.
- 온도는 조리 직후 1이고, `holdSeconds`(60초) 동안 유지된 뒤 `coolPerSecond`(초당 0.05, 약 20초에 0)씩 떨어진다.
- `Item.KeepWarm`이 켜져 있으면 온도가 떨어지지 않는다. `WarmerSlot`이 용기(메인 씬은 공용 밧드, PoC는 워머 트레이)를 받으면 안의 낱개 전부에 켜고, 매 프레임 `warmPerSecond`(초당 0.05)씩 `Item.Warm`으로 온도를 1까지 올린다.
- 따뜻했던 음식이 식어 온도가 0이 되면 `Item.Frozen`이 켜진다. 날재료는 처음부터 0이어도 얼지 않는다. 얼어붙은 음식은 데워지지도(`Warm`), 익지도(`Cook`) 않는다.
- 얼어붙으면 `Item`이 지금 머티리얼을 인스턴스로 복사해 `_BaseColor`를 `frostTint`로 `frostAmount`만큼 섞고, 매끈함(`frostSmoothness`)과 서리빛 발광(`frostGlow`)을 준다. 모델 꼭짓점 중 `iceCount`곳에 얼음 조각 메시(`SM_Food_IceShard`)를 바깥 방향으로 붙인다. 꼭짓점을 읽으므로 음식 FBX는 Read/Write를 켠다. 값은 낱개 프리팹(`P_Item`)의 인스펙터에 있다.
- `PiecePile`은 매 프레임 조각의 머티리얼을 물건 머티리얼과 맞춰, 밧드에 담긴 채 얼어붙은 썬 치킨도 서리빛으로 바뀐다. 조각에는 얼음 조각을 붙이지 않는다.
- 얼어붙은 음식은 `rejectFrozen`이 켜진 용기(튀김 바구니)와 워머 칸에 든 용기가 받지 않는다. `FryerSlot`은 얼어붙은 것이 든 바구니를 내리지 않는다. `ChickenSlicer`와 `Slicer`는 얼어붙은 치킨을 받지 않는다. `WarmerSlot`은 얼어붙은 것이나 잘 익지 않은 것이 하나라도 든 용기를 받지 않는다(`PieceContainer.HasFrozen`, `AllGood`).
- `FryerSlot`은 바구니를 `lowerSeconds`(0.8초)에 걸쳐 내린다. 내린 정도를 일정하게 옮기고 깊이는 그 제곱이라 내릴 때는 천천히 출발한다(Ease In). 끝까지 내려간 뒤부터 익힌다.
- 밧드를 들고 워머 칸을 보면 `PlayerInteractor`가 `IMachineInput.TryGetPreviewPose`가 준 칸 자리에 내려놓기 미리보기를 띄우고, 왼쪽 클릭(넣기)과 오른쪽 클릭(통째로 넣기) 모두 칸에 넣는다. 식용유 통은 오른쪽 클릭으로도 들고 내려놓는다.
- 워머 칸은 비어 있을 때만 칸 상자(`emptyHitBox`)로 시선을 받고, 밧드가 들어오면 그 상자를 꺼서 밧드를 직접 집게 한다. 워머 몸통은 아래 받침과 위 덮개 상자만 둔다.
- `PieceContainer`는 낱개를 `columns`열 격자로 깐다. 좌우 간격은 `spacing`, 앞뒤 간격은 `rowSpacing`(0이면 `spacing`)이다. `perLayer`가 0보다 크면 한 층에 그 개수씩 깔고 `layerHeight`씩 위로 쌓는다. 가라아게 봉지는 `hidePieces`를 끄고 한 층에 6개씩 담아, 투명 창으로 남은 개수가 보인다.
- 흩어 담기 값이 있으면 칸마다 위치(`scatter`, `scatterHeight`), 방향(`randomYaw`), 기울기(`tilt`)를 무작위로 흐트러뜨려 정갈한 격자로 보이지 않게 한다. 무작위 값은 용기마다 정한 씨앗과 칸 번호로 정해서, 낱개를 꺼내도 남은 것이 흔들리지 않는다.
- `pieceScale`은 용기 안에 있는 동안만 낱개 크기에 곱한다. 꺼내면 원래 크기로 돌아온다. 가라아게 봉지는 0.8이다.
- `PiecePile`이 붙은 용기(공용 밧드)는 `kind`(썬 치킨)가 담기면 물건을 숨기고 물건 1개당 `piecesPerItem`(7)개의 낱개 조각 메시를 대신 보인다. 조각 자리는 에디터에서 Unity 물리로 밧드에 7조각씩 5번 떨어뜨려 구워 둔 위치와 회전 목록이고, 더미 모양 `pileCount`(4)개를 이어 붙여 저장했다. 7조각 묶음마다 가운데 조각 메시 5개와 끝 조각 메시 2개를 넣어 구웠다. 빈 밧드에 처음 담길 때 더미 하나를 고르고, 담긴 순서대로 아래 조각부터 채운다. 꺼내면 마지막 물건이 빠지므로 맨 위 7조각이 사라진다. 조각은 물건의 머티리얼(튀김옷 익힘 색, 속살)을 그대로 쓰고 충돌체가 없어, 시선은 밧드에 맞는다.
- 낱개는 용기(`PieceContainer`) 안에 있는 동안 충돌체가 꺼진다. 시선은 용기에 맞고, 용기가 꺼내기와 넣기를 처리한다.
- 손은 "물건 1개" 또는 "낱개 최대 3개" 중 하나만 든다. 낱개를 들고 왼쪽 클릭을 하면, 바라보는 대상이 그 낱개를 꺼낸 곳일 때만 더 꺼내고, 기계 투입구(`IMachineInput`)면 넣고, 아니면 1개 내려놓는다. 그 밖의 대상에 넣기는 오른쪽 클릭이다.
- `PieceContainer.takeByHand`가 켜진 용기(가라아게 봉지, 튀김 바구니, 밧드)만 오른쪽 클릭으로 통째로 든다. 꺼져 있는 주걱은 왼쪽 클릭으로 든다.
- `ChickenSlicer`는 Main 씬의 치킨 슬라이서 기계다. PoC 씬의 `Slicer`는 그대로 둔다.
  - 꺼져 있을 때 치킨(`slicedResult`가 있는 낱개)을 `sliceSecondsByCount` 길이(3개)까지 받아 `slotOffsets` 자리에 차례로 놓는다. 밧드가 있고, 밧드에 받은 개수만큼 자리가 남아 있어야 받는다. `IMachineInput`이라 왼쪽 클릭으로 넣고, 돌기 전에는 맨손 오른쪽 클릭으로 마지막에 넣은 치킨부터 다시 꺼낸다.
  - E(`IInteractable`)는 치킨이 들어 있고 돌지 않을 때만 보인다. 누르면 넣은 개수에 맞는 `sliceSecondsByCount` 시간(1개 2초, 2개 3.75초, 3개 5초) 동안 돌고, 다 갈리면 저절로 꺼진다.
  - 아래 받침판에 공용 밧드(`ID_GNPan`)를 하나 받는다. 밧드는 `PieceContainer`(`takeByHand`)를 가진 `Item`이라 오른쪽 클릭으로 통째로 꺼낸다.
  - 켜져 있는 동안 좌우 두 드럼은 로컬 Z축(앞뒤로 뻗은 축)으로 서로 반대로 돌아 윗면이 가운데로 말려 들어간다. 방향은 드럼의 로컬 x 부호로 정한다.
  - 누름 뚜껑(`pusher`)은 평소에 숨겨 두고, 도는 동안에만 보이며 치킨과 함께 `pushDepth`만큼 내려간다. 시간이 다 되면 치킨 전부가 `ChangeData`로 슬라이스가 되어 밧드에 담기고 뚜껑은 다시 숨는다.
  - 공용 밧드는 튀김과 슬라이스를 함께 담는 용도로 쓸 예정이다. 지금은 `capacity` 5(슬라이스 5인분)로 고정했다. 종류마다 최대량이 달라야 하면 그때 정한다.
- `FryerOil`은 Main 씬 튀김기 루트에 붙어 기름통 하나의 기름 양(`Level`, 0~1)과 더러움(`Dirt`, 0~1)을 가진다. 바구니 칸 3개(`FryerSlot.oil`)가 같은 `FryerOil`을 본다. PoC 씬의 칸은 `oil`이 비어 있어 기름 없이 예전처럼 튀긴다.
  - 붓기. 가득 찬 `OilCan`을 들고 비어 있고 밸브가 닫힌 튀김기를 보며 왼쪽 클릭을 누르고 있으면 `PlayerInteractor`가 `BeginPour`, `SetPour(진행률)`, `FinishPour`를 부른다. 통은 `pourPoint`로 떠서 `tiltAxis` 축으로 `pourTilt`만큼 기울고, 기름 줄기가 입구에서 기름 면까지 곧장 내려간다. `pourSeconds`(3초)를 다 채우면 기름이 가득 차고 통은 `ChangeData`로 빈 통이 되어 손으로 돌아온다. 도중에 손을 떼거나 시선이 벗어나면 `CancelPour`로 처음 상태로 돌아간다. 진행률은 F 길게 누르기와 같은 `CarryProgress` 원형 게이지에 보인다.
  - 튀기기. 바구니는 `CanLower`(가득 차 있고 `Dirt` 1 미만)일 때만 내린다. 내릴 때마다 바구니 안 개수 x `dirtPerPiece`만큼 `Dirt`가 오른다. 내린 바구니는 `HasOil`일 때만 익는다.
  - 배유. `FryerValve`(아래 통 안 밸브 손잡이, 자체 충돌체)를 E로 열면 `drainSeconds` 동안 기름이 줄고, 다 빠지면 `Dirt`가 0이 된다. 밸브가 열려 있으면 붓지 못한다.
  - 기름 덩어리(`SM_Equip_FryerOil`)는 원점이 기름통 바닥이라 y 배율로 양을 보인다. 색은 `MaterialPropertyBlock`으로 깨끗한 색에서 더러운 색으로 섞고, 반투명이라 잠긴 튀김이 비쳐 보인다.
  - 튀김기 충돌체는 루트 상자 하나가 아니라 `충돌체` 아래 벽과 판 여러 개다. 기름통 안의 바구니 칸과 아래 통 안의 밸브를 시선으로 고를 수 있어야 하기 때문이다. 바구니 칸 충돌체는 기름 속(내린 바구니 높이)에 있고, 올린 바구니는 그 위에 있어 올린 바구니를 먼저 고른다.
- `Item.keepBox`가 켜져 있으면 모델 크기로 충돌 상자를 맞추지 않고 프리팹 값을 쓴다. 튀김 바구니는 손잡이를 뺀 몸통(25.6 x 21 x 40cm)만 잡는다. 손잡이까지 잡으면 상자가 앞으로 길게 튀어나와 시선과 내려놓을 자리를 가로막기 때문이다.
- `Item.holdOffset`, `holdYaw`, `holdPitch`는 손에 들 때 손 위치에서 더 옮기고 돌리고 기울이는 값이다. 튀김 바구니는 손잡이가 몸 쪽으로 오게 180도 돌리고, 0.2m 앞으로 0.08m 아래로 옮기고, 앞쪽이 12도 내려가게 기울인다.
- `Item.placeYaw`는 면에 내려놓을 때 면 방향에서 더 돌리는 각도다(`PlaceSurface.TryGetPose`의 `yaw`). 튀김 바구니는 180도라 손잡이가 반대편으로 간다.
- `Item.single`이 켜진 물건(식용유 통, 쓰레기)은 용기가 아니어도 낱개가 아니다(`Item.IsPiece`). 손에 하나만 들고, 왼쪽 클릭과 오른쪽 클릭 모두 들기, 내려놓기, 넣기(쓰레기통에 버리기)를 한다.
- `PieceContainer.emptyResult`가 있으면 마지막 낱개를 꺼내거나 전부 옮긴 순간 `Item.ReplaceWith`로 같은 자리에 그 물건(`P_Pack_KaraageBagEmpty`)을 만들고 자기를 없앤다. 없앤 물건의 `ReplacedBy`에 새 물건을 적어 두고, `PlayerInteractor`는 매 프레임 처음에 손에 든 물건이 바뀌었으면 새 물건을 든다.
- `ItemData.trash`가 켜진 물건이 쓰레기다(빈 봉지 `ID_KaraageBagEmpty`). `TrashBin`은 쓰레기와 음식 낱개(`ItemData.IsFood`, 조리하거나 온도를 쓰는 것)를 받아 없애고, 회전 뚜껑(`flap`, 로컬 X축)을 `swingAngle`에서 줄어들며 `swingCount`번 흔들다 `swingSeconds`에 멈춘다. 쓰레기통 프리팹(`P_Furn_TrashBin`)은 `Movable`(`Appliance`)이다. 버리기 안내 문구는 `PlayerInteractor.ReceiveLabel`이 정한다.
- `FryerSlot`이 바구니를 받으면 바구니의 `Item.Home`에 자기를 적어 둔다. 바구니 내용물을 워머로 전부 옮기면 바구니가 `Home`으로 돌아간다.
- 만족도는 `Customer`가 봉투 안의 완성 메뉴를 보고 계산한다. 익힘, 온도, 포장 정확도에 가중치를 곱해 별 1~5개로 바꾼다.

---

## 5-1. 내려놓기

- 물건은 `PlaceSurface`가 붙은 면에만 내려놓는다. `PlaceSurface`는 같은 오브젝트의 `BoxCollider` 윗면을 놓는 범위로 쓴다. 기구 위, 물건 위, 바닥처럼 `PlaceSurface`가 없는 곳에는 놓이지 않는다.
  - 이유. 예전에는 시선이 닿은 면이 위를 향하기만 하면 놓았다. 그래서 기구 위에 올라가거나, 충돌체와 모델이 어긋나 떠 보이는 문제가 생길 수 있었다.
- 놓을 자리는 `PlaceSurface.TryGetPose` 하나로만 계산한다. 미리보기와 실제 내려놓기가 같은 결과를 쓰므로 둘이 어긋나지 않는다.
  - 시선과 윗면 평면이 만나는 점을 물건 충돌 상자의 바닥 중심으로 쓴다. 그 점이 윗면 범위 안이면 물건이 면 밖으로 걸쳐도 된다. 회전은 면의 방향을 따른다.
  - 다른 충돌체와 겹치면 `Physics.ComputePenetration`으로 겹친 깊이만큼 면을 따라 옆으로 밀어 딱 붙인다(최대 `pushIterations`번). 위아래로만 풀리는 겹침, 다 밀어도 남는 겹침, 밀린 바닥 중심이 면 밖인 경우는 놓지 못한다.
  - `ComputePenetration`은 켜진 충돌체가 있어야 해서, `PlaceSurface`가 처음 쓸 때 Ignore Raycast 층의 트리거 상자("놓기 겹침 검사")를 하나 만든다. 시선 레이캐스트와 겹침 검사에는 잡히지 않는다.
- `PlacementPreview`(플레이어)가 놓일 자리에 든 물건의 렌더러를 복제해 반투명하게 보여 준다. 모양과 색은 그대로 두고 알파만 낮춘다.
- 바닥과 벽도 `PlaceSurface`다. 면 종류(`SurfaceKind`)는 `Top`(기구 윗면), `Floor`(바닥), `Wall`(벽) 세 가지다. 가구, 바닥 장식, 깔개는 `Floor`에만, 벽 장식은 `Wall`에만 놓는다. 물건과 조리 기구는 `Wall`에 놓지 않는다.
  - 예전 `isFloor`(bool)는 `FormerlySerializedAs`로 `kind`에 이어 읽는다. 0은 `Top`, 1은 `Floor`가 된다.

## 5-2. 기구 옮기기

- `Movable`(`Dosirak.Placement`)이 붙은 오브젝트가 옮길 수 있는 기구다. 기구의 루트에 붙인다. 종류(`MoveKind`)는 다섯 가지다. `Wall`, `Rug`는 5-3절에서 설명한다.
  - `Furniture`. 테이블, 선반, 냉장고처럼 바닥에 그리드로 놓는 가구. F 길게 누르기로 든다.
  - `Appliance`. 밥솥, 튀김기처럼 손에 들고 자유 배치하는 조리 기구. F 길게 누르기로 들고 왼쪽 클릭으로 놓는다. F를 짧게 누르거나 오른쪽 클릭하면 취소.
  - `Pack`. 디스펜서, 종이 박스, 주걱 홈. 봉지처럼 오른쪽 클릭으로 통째로 들고 오른쪽 클릭으로 놓는다. 놓는 방식은 `Appliance`와 같다.
  - 기구 크기(`LocalBox`)는 루트 아래 BoxCollider 중 `Item`에 속하지 않은 것을 루트 기준으로 합쳐 구한다.
- `FixtureCarrier`(플레이어)가 드는 동안의 상태를 맡는다. 입력은 `PlayerInteractor`가 읽어 넘긴다. 드는 동안 `PlayerInteractor`의 다른 손 동작은 멈춘다.
  - 들 때 기구 윗면 위 기둥 공간(`riderHeight`)에서, 바닥 높이가 윗면에 닿아 있고 중심이 윗면 안에 있는 `Item`, `Movable`을 찾아 기구의 자식으로 잠시 옮긴다. 놓거나 취소하면 원래 부모로 돌려놓는다.
  - 드는 동안 기구와 올려진 것의 충돌체를 끄고, 끝나면 원래 켜짐 상태로 되돌린다.
  - 가구는 렌더러를 `forceRenderingOff`로 숨기고 제자리에 둔다. 놓을 때 옮기고, 취소하면 다시 보이기만 한다. 놓을 자리는 `PlaceSurface.TryGetGridPose`가 계산한다. 면의 최소 모서리 기준으로 `cellSize` 칸에 맞춘다. 회전은 월드 기준 각도(`yaw`)이고, 비스듬한 가구는 돌아간 바닥 윤곽을 감싸는 사각형을 칸에 맞춘다. 플레이어를 포함한 다른 충돌체와 겹치면 물건과 같은 방식으로 밀어 붙이고, 밀린 방향은 칸에 다시 맞추지 않는다(폭이 10cm 단위가 아닌 기구도 벽에 틈 없이 붙도록). 그래도 겹치면 놓지 못한다.
  - 가구를 드는 동안 바닥을 찾는 시선은 다른 기구와 물건을 통과하고 벽처럼 그 밖의 것에서 멈춘다. 옆 기구를 가리켜도 그 아래 바닥에 대고 밀어 붙일 수 있다.
  - `Appliance`와 `Pack`은 손(`HoldPoint`)에 들고 `TryGetPose`로 물건과 똑같이 놓는다. 손에 든 동안은 `PlaceInHand`가 `LocalBox` 뒷면 왼쪽 위 모서리를 화면 `heldScreenCorner`(뷰포트 0.62, 0.38)에, 앞면을 카메라에서 `heldNearDistance`(0.5m)에 맞춘다. 기구 크기와 상관없이 그 점의 오른쪽 아래(화면의 약 1/7)만 가린다.
    - 손에 든 동안 기구와 올려진 것을 `HeldItem` 층(8번)으로 옮기고, 놓거나 취소하면 원래 층으로 되돌린다. 주 카메라는 이 층을 그리지 않고, 주 카메라 스택에 겹친 오버레이 카메라 "손 카메라"가 이 층만 그린다. 그래서 벽에 붙어도 든 기구가 벽을 뚫고 보이지 않는다. 취소하면 원래 부모와 위치로 돌아간다. `Appliance`는 `yaw` 방향으로 놓고, `Pack`과 물건은 면의 방향을 따른다. `Appliance`는 시선이 닿은 점에 충돌 상자 중심 대신 루트 원점(모델 바닥 중앙)을 놓는다. 손잡이처럼 한쪽으로 튀어나온 부분 때문에 충돌 상자 중심이 몸통 중심과 어긋나도, 돌릴 때 몸통이 제자리에서 돈다.
- 돌리기(`Movable.CanRotate`. `Furniture`, `Rug`, `Appliance`)
  - `FixtureCarrier`가 든 동안의 각도 `yaw`를 가진다. 들 때 지금 놓인 방향에서 시작한다.
  - `PlayerInteractor`가 R 입력을 해석한다. `freeRotateHoldTime`(0.2초. 연타가 끊기지 않을 만큼 짧게)보다 짧게 누르면 `StepRotate(rotateStep)`로 다음 45도 배수까지 돌린다. 그보다 길게 누르고 있으면 `BeginFreeRotate`로 들어가 마우스 좌우를 `Rotate`로 넘기고, 떼면 `EndFreeRotate`를 부른다.
  - 마우스로 돌리는 동안 `FixtureCarrier`는 시작할 때 미리보기 자리의 루트 원점(`anchor`, 모델 바닥 중앙)을 축으로 제자리 회전만 보여 주고, 칸 맞추기와 겹침 검사와 놓기를 하지 않는다. 떼면 다음 `Tick`부터 다시 시선을 따라 칸에 맞춘다. 시선이 멈춰 있었으므로 그 근처 칸으로 옮겨진다.
  - R을 누르고 있는 동안 `PlayerController.LookLocked`를 켜서 시선을 멈춘다.
- 그리드 끄고 켜기. `FixtureCarrier.gridOn`을 G(`GridToggle`)로 바꾼다. 끄면 `cellSize` 대신 0을 넘겨 `TryGetGridPose`, `TryGetWallPose`가 칸에 맞추지 않고, 그리드 선도 숨긴다.
- `PlacementPreview`는 대상 루트 아래 렌더러를 복제하므로, 자식으로 옮겨 둔 올려진 것까지 함께 보여 준다. 숨김(`forceRenderingOff`)은 복제할 때 무시한다.
- `PlacementGrid`(플레이어)가 가구를 드는 동안 시선이 닿은 바닥 주변에 그리드 선을 보여 준다. 선 위치는 놓는 칸과 같은 기준이다.
- 가벽, 문(별도 건설 모드 키)은 아직 없다. 새로 산 기구는 택배 상자를 풀어 든다(5-4).

## 5-3. 인테리어

GDD 7장 "인테리어"의 구조다. 새 인터페이스는 만들지 않고, 기존 `Movable`과 `PlaceSurface`를 넓힌다.

- 구현함. 면 종류, 벽 장식, 깔개, 바닥 장식과 올려놓기 장식(기존 종류 그대로), 바닥재와 벽지 봉투. 메인 씬 "가게/인테리어 시험" 아래 임시 상자 4개와 봉투 2개로 시험한다.
- PC 구매와 택배는 5-4에 있다.
- 아직 없음. 가벽.

**놓는 방식과 `MoveKind`**

| 인테리어 종류 | `MoveKind` | 놓는 면 | 비고 |
|---|---|---|---|
| 바닥 장식 | `Furniture` (기존) | 바닥 | 가구와 같다 |
| 올려놓기 장식 | `Appliance` (기존) | 윗면, 바닥 | 조리 기구와 같다 |
| 벽 장식 | `Wall` (새로) | 벽 | 벽 면 10cm 그리드, 방향은 벽의 법선으로 고정, 돌리지 않음 |
| 깔개 | `Rug` (새로) | 바닥 | 바닥 그리드, 가구처럼 돌린다. 겹침 검사는 다른 깔개하고만 한다 |

- 벽 면은 `Wall` 면의 `BoxCollider` 옆면 중 시선이 맞은 면이다(`PlaceSurface.TryGetWallFace`). 면은 `SurfaceFace`(모서리, U, V, 법선, 폭, 높이)로 나타내고, `PlacementGrid`는 바닥과 벽 모두 이 값으로 그린다.
- `Wall`은 `FixtureCarrier`의 가구 흐름(숨기고 미리보기, 그리드 칸, 밀어 붙이기)을 벽 평면에서 그대로 쓴다(`PlaceSurface.TryGetWallPose`).
  - 장식의 뒷면(`LocalBox`의 -Z면)이 벽에 닿고 앞(+Z)이 벽 바깥을 본다. 그래서 벽 장식 모델은 앞을 +Z로 만든다.
  - 벽을 따라서만 밀어 붙인다. 밀린 뒤 벽 끝(문, 창구 자리) 밖으로 나가면 놓지 못한다.
  - 벽을 찾는 시선은 바닥을 찾을 때처럼 다른 기구와 물건을 통과한다.
- `Rug`는 충돌체를 트리거로 두어 플레이어와 가구를 막지 않는다. 가구의 겹침 검사는 트리거를 무시하므로, 깔개 위에 가구를 놓아도 가구는 바닥 `PlaceSurface`에 놓인 것으로 계산한다.
  - 깔개를 놓을 때만 트리거까지 검사하고, 그중 다른 깔개하고만 겹침을 본다(`TryGetGridPose`의 `rugsOnly`).
  - 깔개 루트에 `Floor` 면을 붙인다. 시선 레이캐스트는 트리거에도 맞으므로, 깔개를 보고 물건을 놓거나 깔개를 들 수 있다.
- 기구를 옮기면 위에 올린 것도 함께 옮겨지는 규칙(5-2)은 올려놓기 장식에도 그대로 적용된다. 깔개는 위의 가구를 함께 옮기지 않는다.

**SO 데이터 (새로)**

| 이름 | 담는 값 |
|---|---|
| `ShopItemData` | PC 구매 목록 한 줄. 5-4에 정리했다 |
| `FinishData` | 바닥재나 벽지 한 종류. 이름, 머티리얼, 어느 면에 바르는지(`FinishTarget` 바닥, 벽). 구현함 (`Assets/02. Data/Interior/FD_*`) |

- 조리 기구도 같은 `ShopItemData`로 판다. 기구와 인테리어는 분류만 다르다.
- 단체 주문 보상 피규어는 가격 없이 보상으로 지급되는 `ShopItemData`다.

**바닥재와 벽지**

- 바르는 단위는 벽 한쪽 면 전체, 또는 바닥 전체다(GDD 7장).
- 바를 수 있는 바닥과 벽 상자에 `FinishSurface`(MonoBehaviour)를 붙인다. `FinishTarget`(바닥, 벽)을 가진다.
  - 메시는 면마다 머티리얼 슬롯이 나뉜 상자 `SM_Shell_FaceCube`(`Assets/05. Art/Models/Shell/`)다. 슬롯 순서는 +X, -X, +Y, -Y, +Z, -Z이고, 바르면 그 면의 슬롯만 `FinishData.Material`로 바꾼다.
  - 바닥은 윗면만, 벽은 옆면(앞뒤좌우)만 바른다. 벽의 바깥 면도 바를 수 있다.
- 한 면은 같은 종류의 `FinishSurface` 면 중 법선이 같고 같은 평면(오차 `planeTolerance`)에 있는 면을 모두 모은 것이다. 문과 창구로 나뉜 벽 조각도 한 면이 된다. 나중에 가벽도 `FinishSurface`를 붙이면 따로 손대지 않아도 바를 수 있는 면이 된다.
- 바닥재와 벽지는 재료 봉지와 같은 구조다. 롤 하나가 낱개 `Item`이고, 봉투는 `Item`과 `PieceContainer`(`takeByHand`)다. 봉투 프리팹은 `P_FinishBag`이다.
  - 낱개의 `ItemData.finish`에 바를 `FinishData`를 넣는다. 이 칸이 있는 낱개만 바를 수 있다. 1봉지 개수(`perBag`)가 봉투에 든 개수다(지금 4개).
  - 꺼내기, 손에 최대 3개 들기, 다시 넣기, 봉투째 들기와 내려놓기는 다른 봉지와 같다.
  - 씬에 미리 놓아 둔 봉투는 `PieceContainer.fillPiece`로 시작할 때 채운다. PC 구매로 꺼낼 때는 `ItemFactory.Create`로 채운다.
- `PlayerInteractor.PlanPaint`가 왼쪽 클릭의 다른 동작보다 먼저 바르기를 본다. 손에 든 낱개(없으면 든 봉투의 맨 위 낱개)에 `finish`가 있고 `FinishPainter.Preview`가 바를 수 있다고 하면, 그 낱개 하나를 없애고 바른다.
  - 이미 같은 재질인 면을 보면 바르기가 잡히지 않으므로, 원래 왼쪽 클릭 동작(내려놓기 등)을 한다.
  - 다 쓴 봉투는 다른 봉지처럼 빈 채로 남는다.
- `FinishPainter`(플레이어)가 면 찾기, 미리보기, 피드백을 맡는다.
  - 미리보기. 바를 면마다 얇은 판(Unity 기본 Quad)을 면에서 `drawOffset`만큼 띄워 새 재질(`PlacementPreview.MakeTransparent`)로 보여 준다. 투명도가 `previewAlphaMin`과 `previewAlpha` 사이를 `pulseSeconds` 주기로 오가며 깜빡여, 지금 어느 면을 겨누는지 알려 준다. 이미 같은 재질이면 보여 주지 않고 바르지도 않는다.
  - 피드백. 바른 면 위에 흰 판을 `flashSeconds` 동안 띄웠다가 흐리게 사라지게 한다.
  - 판은 충돌체가 없어 시선 레이캐스트를 막지 않는다.

---

## 5-4. PC 구매와 택배

GDD 7장 "PC 구매와 택배"의 구조다. 새 인터페이스는 만들지 않는다.

**`ShopItemData` (SO, `Dosirak.Data`)**

| 값 | 뜻 |
|---|---|
| `displayName`, `icon`(Texture2D), `price`, `unlockLevel` | 이름, 아이콘, 가격, 해금 레벨(아직 쓰지 않음) |
| `category` | `ShopCategory`. 기구, 인테리어, 바닥재와 벽지, 재료. 구매 창의 탭이다 |
| `fixturePrefab` | 기구와 장식. 상자를 풀면 만들 `Movable` 프리팹 |
| `bagBox`, `bagPrefab`, `bagKind`, `fillKind`, `piecePrefab` | 봉지로 파는 것. `bagBox`는 담을 상자 프리팹이고, 나머지는 `ItemFactory.Create`에 그대로 넘겨 봉지를 만든다. 한 상자에 `bagsPerBox`(4)봉지 |

- 둘 중 하나만 채운다. `fixturePrefab`이 있으면 기구 상자, 없으면 봉지 상자다.
- 상품 에셋은 `Assets/02. Data/Shop/`, 아이콘은 `Assets/05. Art/Icons/T_Icon_*`에 둔다. 아이콘은 프리팹을 카메라로 찍어 만든다.

**런타임 (`Dosirak.Shop`)**
- `Wallet`(씬에 하나). 돈(`startMoney` 인스펙터 값에서 시작), `TrySpend`, 바뀌면 알리는 이벤트. 메인 씬 HUD가 오른쪽 위에 보여 준다.
- `ShopTerminal`(PC). `IInteractable`. E를 누르면 `PcDesktop.Open`을 부른다.
- `PcDesktop`(PC 화면, uGUI 캔버스). 열면 `PlayerController.MenuOpen`으로 커서를 풀고, 카메라를 `viewAnchor`(모니터 화면 가운데, 앞이 화면 안쪽) 앞으로 `zoomSeconds` 동안 옮긴다. 거리는 화면 크기(`screenSize`)가 화면의 `fill`(0.85)만큼 차도록 카메라 시야각으로 계산한다. 다 다가가면 모니터 화면 네 모서리를 화면 좌표로 바꿔 UI를 그 자리에 맞추고, `bootSeconds` 동안 부팅 화면(로딩 막대)을 보인 뒤 바탕화면을 보인다. 바탕화면의 앱 아이콘은 `ShopWindow.Open(분류 목록)`을 부른다. 앱은 재료 주문(재료)과 상점(기구, 인테리어, 바닥재와 벽지) 둘이다. `CloseMenu`(Esc)는 앱이 열려 있으면 앱을 닫고, 바탕화면이면 카메라를 되돌린 뒤 PC를 끈다. 카메라 위치는 `PlayerController`가 커서가 풀린 동안 건드리지 않으므로, 끝나면 열기 전 로컬 자리로 되돌린다.
- `ShopWindow`(PC 앱 창). 받은 분류만 탭으로 보이고, 상품 줄(아이콘, 이름, 가격, 구매 버튼), 지금 돈, 닫기 버튼을 둔다. 닫기 버튼은 바탕화면으로 돌아간다. 구매는 `Wallet.TrySpend`가 되면 `DeliveryZone.Order`에 넘긴다.
- `DeliveryZone`(뒷마당). 주문을 줄에 넣고 `deliverySeconds` 뒤에 빈 칸(`slots` 자리 목록)에 상자를 만든다. 빈 칸이 없으면 날 때까지 기다린다. 칸은 그 자리에 다른 충돌체가 없으면 빈 것으로 본다.
- 봉지 상자는 기존 `CardboardBox`로 만든 프리팹이다. 봉지 모양에 따라 두 가지다. 납작한 봉지(재료)는 `P_DeliveryBox_Flat`(2줄 2층), 롤이 서 있는 봉투(바닥재와 벽지)는 `P_DeliveryBox_Tall`(4줄 1층). `CardboardBox.Init`으로 내용물(`ShopItemData`의 봉지 값과 개수)을 받아 `Start`에서 채운다. `Movable`(`Pack`)이라 오른쪽 클릭으로 통째로 든다.
- 기구 상자는 `DeliveryBox`(`P_DeliveryBox_Fixture`)다. 상품 크기에 맞춰 상자 크기를 바꾼다. `IInteractable`의 `Use`는 아무것도 하지 않고, `PlayerInteractor`가 E 입력에서 `DeliveryBox`를 보면 `Unpack`(상자를 없애고 그 자리에 기구를 만듦)한 기구를 `FixtureCarrier.PickUp`에 넘긴다. 취소하면 `FixtureCarrier`가 원래 자리, 곧 상자가 있던 자리에 놓는다.
- 상자 모양은 `BoxModel`(`Dosirak.Shop`)이 `size`에 맞춰 코드로 만든다. 몸통, 위 이음매를 따라 끝면으로 내려오는 테이프, 긴 옆면 두 곳 오른쪽 아래의 취급주의 인쇄, 경첩에 달린 윗날개 두 장이다. UV는 미터를 `textureMeters`로 나눈 값이라 상자 크기가 바뀌어도 종이 결과 테이프 폭이 그대로이고, 인쇄도 실제 크기(`markSize`, 약 12cm)를 지킨다. 봉지 상자(`Flat` 0.35x0.20x0.55, `Tall` 0.43x0.31x0.53)는 `partColliders`로 벽과 바닥과 날개에 충돌체를 단다. 기구 상자는 `DeliveryBox.Init`이 상품 크기로 `BoxModel.Build`를 부르고, 날개는 열리지 않는다(E로 바로 풂). 머티리얼은 `M_Pack_Cardboard`, `M_Pack_Tape`, `M_Pack_FragileMark`(알파 클립)다.
- 상자 면에는 아이콘을 붙이지 않는다. 내용물은 `IInfoSource`로 설명 패널에 보인다.
- `CardboardBox`는 `BoxModel`이 있으면 그 날개를 쓴다(PoC 상자는 인스펙터 날개 그대로). 열고 닫을 때 날개 각도를 `openSeconds`(0.5초) 동안 t제곱 이즈인으로 바꾼다.

**놓을 수 없는 자리 표시**
- `PlaceSurface`의 `TryGetPose`, `TryGetGridPose`, `TryGetWallPose`는 겹쳐서 놓지 못할 때도 마지막으로 계산한 자리를 `pose`에 넣어 돌려준다. 면을 못 찾았거나 면보다 커서 자리를 계산하지 못했으면 `pose`는 기본값이다.
- `FixtureCarrier.Tick`은 놓지 못해도 자리가 계산됐으면 `PlacementPreview.Show(target, pose, blocked: true)`로 빨간 미리보기를 보인다. 색은 `PlacementPreview.blockedColor` 인스펙터 값이다.
- 그리드로 놓는 것(가구, 깔개, 벽 장식)은 손에 보이지 않으므로, 자리를 계산하지 못했을 때도(허공, 면 밖) `FixtureCarrier.AimPose`가 정한 시선 끝 자리에 빨간 미리보기를 보인다. 시선이 `reach` 안에서 발밑 높이 평면에 닿으면 그 점, 아니면 시선 끝 바로 아래 발밑 높이다. 벽 장식은 시선 끝에 띄워 플레이어 쪽을 보게 한다.
- 가구와 깔개는 시선이 바닥에 닿지 않으면 `FixtureCarrier.AimPoint`(시선 끝 아래 발밑 높이 점, 벽처럼 막는 것이 있으면 그 앞까지)의 `aimDropHeight` 위에서 아래로 시선을 쏴 바닥을 찾고, 찾으면 그 시선으로 `TryGetGridPose`를 불러 놓을 자리를 정한다.

---

## 6. 입력 액션 [PoC]

| 액션 | 현재 키 | 행동 |
|---|---|---|
| Move | WASD | 이동 |
| Look | 마우스 이동 | 시선 |
| Hand | 마우스 왼쪽 | 기본 손 동작. 꺼내기, 넣기(든 용기에서 1개, 기계 투입구에 넣기), 들기, 내려놓기, 담기, 건네기. 식용유 통을 들고 튀김기를 보며 누르고 있으면 기름 붓기 |
| Whole | 마우스 오른쪽 | 낱개를 꺼낼 수 있는 용기를 통째로 들고 내려놓기, 전부 옮기기. 든 낱개를 용기에 넣기와 꺼낸 곳에 다시 넣기. 기계 투입구에서 다시 꺼내기. 식용유 통 들고 내려놓기. 디스펜서, 종이 박스, 주걱 홈(`Pack`) 통째로 들고 내려놓기 |
| Use | E | 기구 조작. 튀김기 바구니 내리기와 올리기, 배유 밸브 열기와 닫기, 슬라이서 켜기, 박스 열기와 닫기, PC 구매 창 열기, 택배 상자 풀기 |
| Carry | F (길게 누르기, Hold) | 가구와 조리 기구 들기. 들고 있을 때 짧게 누르면 취소(오른쪽 클릭으로도 취소) |
| Rotate | R | 가구, 깔개, 조리 기구를 든 동안 짧게 누르면 45도 돌리기, 0.2초 넘게 누르고 있으면 마우스 좌우로 제자리에서 자유롭게 돌리기 |
| GridToggle | G | 가구, 깔개, 벽 장식을 든 동안 그리드 끄고 켜기 |
| Sprint | 왼쪽 Shift (누르는 동안) | 달리기 |
| Jump | Space | 점프. 앉은 동안에는 하지 않는다 |
| Crouch | 왼쪽 Ctrl (누르는 동안) | 앉기. 머리 위가 막혀 있으면 키를 떼도 일어서지 않는다 |
| ToggleCursor | Tab | 마우스 커서 잠금과 해제 |
| CloseMenu | Esc | PC 앱 닫기, 바탕화면에서는 PC 나가기 |

- 키 배치는 PoC를 직접 해 보며 바꾼다. 자세한 규칙은 GDD 3절 "손 동작" 표를 따른다.
- 조작 안내의 키는 액션 바인딩에서 읽어 온다. 키를 바꾸면 안내도 같이 바뀐다. 마우스 버튼은 회색 마우스 그림에 그 버튼만 빨갛게 칠한 그림(`T_UI_MouseLeft`, `T_UI_MouseRight`)으로, 키보드 키는 평평한 둥근 사각(`T_UI_KeyCap`) 안에 글자로 보인다. 길게 누르는 것(`ActionHint.Hold`)은 그림 본의 자식 "고리"(`T_UI_HoldRing`, 3/4 원)를 켜서 보인다.
- 이동 수치(걷기, 달리기, 앉아 걷기 속도, 점프 높이, 서 있는 키와 앉은 키, 눈높이)는 `PlayerController` 인스펙터 값이다.
- 메인 씬은 `PlayerHud`가 조준점, F 길게 누르기 게이지, 돈을 보여 준다. 조작 안내는 설명 패널이 맡는다.

**설명 패널 (`InfoPanel`, `Dosirak.Player`)**
- 조준점 오른쪽 고정 자리(`anchoredPosition` 인스펙터 값)에 뜬다. 맨 위에 조작 안내 칩 줄, 그 아래 주문 전표 모양 종이(이름, 눈송이, 점선, 내용물 줄, 메모, 게이지), 종이 오른쪽 밖에 체온계를 둔다. 모두 배민 주아체다.
- 내용은 두 곳에서 받는다. 해야 할 일을 나눠서, 패널은 그리기만 하고 무엇을 보일지는 모른다.
  - 조작 안내: `PlayerInteractor.Hints`(`IReadOnlyList<ActionHint>`). `ActionHint`는 액션, 함께 보일 다른 액션(`Alt`, 취소의 F와 오른쪽 클릭), 문구, 길게 누르기 여부다. 지금 그 대상에 실제로 할 수 있는 것만 들어 있으므로, 상관없는 물건을 들고 밥솥을 보면 안내 없이 밥솥 설명만 보인다. PoC용 `Prompt` 문자열은 같은 목록에서 만든다.
  - 대상 설명: 맞은 충돌체에서 부모 쪽으로 가장 가까운 `IInfoSource`. 그 위에 `CoversHeldItems`인 것이 있으면 그것을 쓴다(튀김기 칸에 걸린 바구니는 칸이 설명).
- 보이는 규칙. 대상 설명이 있으면 안내와 설명을 함께, 설명은 없고 안내만 있으면(바닥에 놓기) 안내 칩만, 둘 다 없으면 손에 든 것의 설명만 보인다. 커서가 풀려 있으면 숨긴다. 기구를 들고 배치하는 동안은 대상이 없으니 안내 칩만 보인다.
- `InfoSheet`(`Dosirak.Interaction`, 일반 클래스)는 한 장의 설명을 담는다. `Title`, `Cold`(눈송이), 줄 목록(아이콘, 이름, 오른쪽 값 "x6"), `Note`(익힘 같은 한 줄), 게이지(이름, 0~1 값, 선 자리 둘, 막대 안 글씨), 체온계(0~1 온도, 얼어붙음). 패널은 매 프레임 같은 `InfoSheet`를 비우고 다시 받는다.
- `Item.Describe`: 이름은 자기 `ItemData`. 용기면 담긴 것을 종류별로 묶어 줄로 보이고, 담긴 것 중 가장 차가운 것의 온도를 체온계로, 익힘이 다르면 "익힘 섞임"을 메모로 보인다. 낱개면 자기 온도와 익힘. 자기나 담긴 것에 `needsFridge`가 있으면 눈송이를 켠다.
- `FryerSlot.Describe`: 이름 "튀김기 바구니", 바구니에 담긴 것 줄, 튀김 정도 게이지(담긴 것의 평균 `CookSeconds`를 `gaugeSeconds`로 나눈 값, 막대 안 왼쪽에 %). `InfoPanel`은 게이지 막대를 `GaugeMarks`(`goodFrom`, `burntFrom`)로 세 구간(`rawZone` 연한 노랑, `goodZone` 주황 갈색, `burntZone` 검붉은색, 색은 각 Image 값)으로 나누고, 진행률부터 끝까지를 반투명 먹색 덮개(`gaugeCover`)로 덮는다. % 글씨는 `gaugeTextFlip`(0.12)보다 차면 먹색, 덜 차면 크림색이다. 바구니가 없으면 "바구니 없음" 메모. 체온계는 보이지 않는다.
- 이름만 있는 기구(작업대, 냉장고, 쓰레기통, PC, 워머, 밥솥 등)는 `NameLabel`(`displayName` 하나)을 붙인다. 기구 프리팹에도 붙인다.
- 이전의 `FoodStatusPanel`과 `PlayerHud`의 아래 안내 글줄은 지웠다. PoC 씬은 그대로 `PoCHud`(IMGUI)를 쓴다.

---

## 7. 폰트

- 모든 글씨는 배민 주아체(`Assets/08. Fonts/BMJUA_ttf.ttf`)를 쓴다.
- TextMeshPro용 동적 폰트 에셋은 `Assets/08. Fonts/BMJUA_SDF.asset`이다. 아틀라스 채우기 모드는 Dynamic이라 처음 쓰는 글자를 그때 아틀라스에 추가한다. 빌드할 때는 동적으로 추가된 글자를 비운다.
- `TMP Settings`의 기본 폰트를 이 에셋으로 지정했다. 새 TMP 텍스트는 따로 고르지 않아도 이 폰트가 된다.
- IMGUI는 TMP 에셋을 쓸 수 없어서, PoC HUD는 같은 TTF를 `Font`로 직접 받는다.

---

## 8. PoC 씬 재생성

- 메뉴 `Dosirak > PoC > Build Chicken Mayo Scene`을 실행하면 데이터, 프리팹, 씬(`Assets/04. Scenes/PoC/PoC_ChickenMayo.unity`)을 다시 만든다.
- 씬을 손으로 고쳤다면 재생성 시 덮어쓰이니 주의한다.

---

## 9. 에디터 설정

- Enter Play Mode Settings에서 도메인 리로드를 껐다 (`ProjectSettings/EditorSettings.asset`). 플레이 버튼을 누르면 리로드 없이 바로 시작한다.
- 씬 리로드는 켜 둔다. 플레이를 끄면 씬이 원래대로 돌아온다.
- 스크립트를 고친 뒤의 컴파일과 리로드는 그대로 일어난다. 이건 끌 수 없다.
