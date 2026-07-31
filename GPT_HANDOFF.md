# Unity 슬라이딩 퍼즐 GPT 인수인계

## 저장소 상태

- 저장소: https://github.com/tjdgus1494-cmd/unity-sliding-puzzle
- 브랜치: `main`
- 기준 커밋: `5369cbf` (`feat: refine hard mode tutorial and reward UX`)
- Unity: `6000.5.3f1`
- 언어: C#
- 이 ZIP은 Git이 추적하는 프로젝트 파일과 이 인수인계 문서만 포함한다.
- `Library`, `Temp`, `Logs`, `.git`, 로컬 사용자 설정과 빌드 캐시는 제외했다.

## 프로젝트 구조

- Scene은 `MainMenuScene`과 `GameScene` 두 개다.
- UI와 주요 오브젝트는 Scene에 연결된 Prefab Instance로 관리한다.
- `MainMenuScreen.prefab`: 로그인 이후 메인 메뉴, 스테이지·난이도 선택, 순위표, 규칙/튜토리얼 진입.
- `GameScreen.prefab`: 게임 HUD, 가변 크기 퍼즐 보드, 하드 모드 설정, 결과 및 규칙 UI.
- `Tile.prefab`: 3×3·4×4·5×5가 공통으로 사용하는 타일 원본.
- Inspector `OnClick`은 사용하지 않고 C#에서 이벤트를 연결한다.
- Prefab Instance Unpack과 기존 `.meta` GUID 재생성은 하지 않는다.

## 현재 구현 기능

### 로그인·메인 메뉴

- 임의 8자리 ID 발급 및 저장된 ID 로그인.
- 로그인 전 화면과 로그인 이후 메인 메뉴 분리.
- 로그아웃 시 저장 ID 제거.
- 시작하기를 누르면 3×3·4×4·5×5 스테이지와 난이도 1~4 선택 UI 표시.
- 순위표는 ID별 최고 기록을 이동 횟수/클리어 시간 기준으로 표시.
- 1·2·3위 금·은·동 표시.

### 퍼즐

- 하나의 공통 `boardSize` 로직으로 3×3, 4×4, 5×5 지원.
- 동적 타일 생성, 행/열 계산, 가장자리 이동 판정, 빈칸 갱신, 클리어 판정.
- 유효 이동을 반복하는 방식의 해결 가능한 셔플.
- 보드 크기에 맞춰 GridLayoutGroup 셀 크기 자동 계산.
- 다시하기, 셔플, 이동 횟수, 진행 시간, 클리어 팝업.
- 3×3 Normal에서만 최적 이동 힌트 지원.
- 4×4·5×5 Normal 및 Hard에서는 힌트 대신 규칙 버튼 사용.
- 게임 화면의 돌아가기는 이전 UI 단계 또는 메인 메뉴로 복귀하는 흐름으로 통합.

### 하드 모드

- 기본 제한 시간:
  - 3×3: 3분
  - 4×4: 5분
  - 5×5: 10분
- 시작 시 전체 보드 5초 공개.
- 난이도별 공식 규칙 프리셋은 `GameDifficultyCatalog`에서 관리.
- 구현된 규칙:
  - 블라인드
  - 빈칸 주변 시야
  - 같은 타일의 즉시 되돌리기 금지
  - 30초마다 화면을 0°↔90°로 회전 후 원상복귀
- 회전은 표시 인덱스만 바꾸며 논리 배열, 빈칸, 정답 및 클리어 기준은 회전하지 않는다.
- 점프권은 실제 하드 게임 시작 시 자동 지급하지 않는다.
- 점프 로직과 해결 가능성 검사는 유지하며 튜토리얼에서 반복 연습할 수 있다.

### 노란 선물상자 보상 타일

- 보상 타일은 밝은 노란색과 `Tile.prefab` 내부의 선물상자 도형으로 표시한다.
- `↔` 문자와 외곽 Outline은 사용하지 않는다.
- 숫자는 기호 없이 진한 색으로 표시한다.
- 상태 전환:
  1. 보상 획득 전: 노란 타일 + 선물상자 배경.
  2. 타일을 움직인 직후: 즉시 되돌리기 제한 때문에 배경은 빨간색이 되지만 선물상자 배경은 유지.
  3. 정답 위치에 도착: 숫자 교환 1회 획득.
  4. 보상 획득 후: 선물상자와 빨간 제한 표시를 제거하고 일반 타일로 복귀.
- 하드 시작 설정 화면은 점프 보너스 대신 이 보상 상자 규칙을 설명한다.

### 숫자 교환·점프

- 숫자 교환은 선택한 두 숫자의 값을 교환한다.
- 점프는 선택한 숫자 타일과 빈칸을 직접 교환한다.
- N×N 해결 가능성 검사를 유지한다.
- 실제 게임에서는 진행을 악화시키는 특수 동작 제한을 유지한다.
- 튜토리얼에서는 해결 가능성만 유지하며 교환·점프를 반복 연습할 수 있다.

### 체험형 튜토리얼

- 실제 `Tile.prefab`, `PuzzleBoardView`, `PuzzleBoardModel`을 재사용하는 독립 4×4 보드.
- 기록, 제한 시간, 이동 횟수와 순위표에 영향을 주지 않는다.
- 블라인드 설명은 보드 위에 계속 표시하며 숨김 개수·교체 주기·현재 숨김 숫자를 보여준다.
- 블라인드, 주변 시야, 즉시 되돌리기 제한, 회전, 보상 상자+교환, 점프 체험 지원.
- 교환:
  1. 아래 작은 `교환` 버튼을 먼저 누른다.
  2. 타일 두 개를 선택하면 즉시 교환한다.
  3. 다시 연습하려면 `교환` 버튼을 다시 누른다.
- 점프:
  1. 아래 작은 `점프` 버튼을 먼저 누른다.
  2. 후보 타일 하나를 선택하면 즉시 점프한다.
  3. 다시 연습하려면 `점프` 버튼을 다시 누른다.
- 버튼을 누르기 전에는 해당 후보 타일 입력을 차단한다.

### 입력 성능

- 타일은 `IPointerDownHandler`와 `ISubmitHandler`로 빠르게 입력한다.
- 이동마다 보드 또는 레이아웃 전체를 재생성하지 않는다.
- 변경된 두 셀과 필요한 표시 상태만 갱신한다.
- 플레이 중 타일 Instantiate/Destroy를 하지 않는다.
- 무효 입력은 전체 Refresh를 실행하지 않는다.

## 핵심 파일

- `Assets/_project/Scripts/Core/GameFlowController.cs`
- `Assets/_project/Scripts/Core/HardModeRuntime.cs`
- `Assets/_project/Scripts/Puzzle/PuzzleBoardModel.cs`
- `Assets/_project/Scripts/Puzzle/PuzzleBoardView.cs`
- `Assets/_project/Scripts/Puzzle/TileView.cs`
- `Assets/_project/Scripts/Puzzle/TilePresentationState.cs`
- `Assets/_project/Scripts/Puzzle/HardModePresentationBuilder.cs`
- `Assets/_project/Scripts/Puzzle/HardModeSpecialActions.cs`
- `Assets/_project/Scripts/Puzzle/PuzzleSolvability.cs`
- `Assets/_project/Scripts/UI/GameScreenController.cs`
- `Assets/_project/Scripts/UI/MainMenuScreenController.cs`
- `Assets/_project/Scripts/UI/HardRuleGuidePanelController.cs`
- `Assets/_project/Scripts/UI/HardRuleGuideDemoController.cs`
- `Assets/_project/Scripts/UI/ResultPopupController.cs`
- `Assets/_project/Scripts/Config/GameMode.cs`
- `Assets/_project/Scripts/Config/HardModeConfig.cs`
- `Assets/_project/Scripts/Config/StageConfig.cs`
- `Assets/_project/Scripts/Editor/HardModeUiPrefabMigration.cs`
- `Assets/_project/Scripts/Editor/HardModeImplementationValidator.cs`
- `Assets/_project/Scripts/Editor/HardRuleGuideValidator.cs`
- `Assets/_project/Scripts/Editor/PuzzleInputPerformanceValidator.cs`
- `Assets/_project/Scripts/Editor/ProjectStructureValidator.cs`
- `Assets/_project/Prefabs/Components/Tile.prefab`
- `Assets/_project/Prefabs/Screens/MainMenuScreen.prefab`
- `Assets/_project/Prefabs/Screens/GameScreen.prefab`

## 검증 결과

기준 커밋에서 다음 검증을 통과했다.

- Unity C# 컴파일 성공.
- 실제 프로젝트 `dotnet build Assembly-CSharp-Editor.csproj --no-restore`: 경고 0, 오류 0.
- `HardModeImplementationValidator`: PASS.
- `HardRuleGuideValidator`: PASS.
- `PuzzleInputPerformanceValidator`: PASS.
- `ProjectStructureValidator`: PASS.
- 통합 `HardRuleGuideValidator.ValidateCompleteProjectFromCommandLine`: COMPLETE PASS.
- 3×3·4×4·5×5 빠른 연속 입력 검사 통과.
- 튜토리얼 동일 보드 교환 50회, 점프 100회 반복 검사 통과.

## 다음 GPT에게 요청할 때의 주의사항

- 문서보다 실제 소스·Prefab·Scene 상태를 우선한다.
- 기존 Normal과 Hard 게임 로직을 불필요하게 재작성하지 않는다.
- 숫자 교환·점프의 solvability 검사를 유지한다.
- 콤보 기능은 현재 구현하지 않는다.
- `git reset`, `git restore`, `git clean`, 강제 push를 사용하지 않는다.
- Scene Prefab Instance를 Unpack하지 않는다.
- 기존 `.meta` 파일과 GUID를 삭제하거나 재생성하지 않는다.
- Prefab 원본을 수정하고 C# 이벤트 연결 방식을 유지한다.
