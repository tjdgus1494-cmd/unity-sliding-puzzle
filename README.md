# Unity Sliding Puzzle

Unity와 C#으로 제작한 모바일 세로형 슬라이딩 타일 퍼즐 프로토타입입니다. 메인 메뉴에서 3×3·4×4·5×5 스테이지를 선택할 수 있으며, 로컬 플레이어 ID, 크기별 플레이 기록과 순위표를 제공합니다. 메인 메뉴와 게임은 두 개의 Scene으로 분리했습니다.

## 현재 구현 기능

- `StageConfig.GridSize`에 따라 풀 수 있는 상태로 생성되는 3×3·4×4·5×5 슬라이딩 퍼즐
- 메인 메뉴의 스테이지 선택 버튼과 현재 선택 표시
- Stage 1(3×3/20회), Stage 2(4×4/60회), Stage 3(5×5/100회) 셔플 프리셋
- 타일 이동 횟수와 초 단위 진행 시간 표시
- 같은 초기 보드로 다시하기 및 새 보드 섞기
- 3×3 최적 힌트와 남은 최적 이동 수 표시
- 실제 3×3 힌트를 사용한 기록의 순위 등록 제외
- 클리어 판정과 결과 팝업
- 로컬 JSON 기반 이동 횟수·클리어 시간 순위표
- 플레이어 ID별 최고 기록 한 건 표시
- 1·2·3위 금·은·동 표시와 현재 ID 강조
- 랜덤 8자리 로컬 ID 발급 및 로그인
- ID를 유지한 채 로그인 화면으로 돌아가기
- 로그아웃 시 현재 저장 ID 삭제
- 결과 팝업에서 순위표를 닫으면 결과 팝업 복원
- Scene에 미리 배치된 UI Prefab Instance 사용
- Tile과 RankingRow만 필요할 때 런타임 생성

로그아웃은 현재 ID만 삭제하며 기존 ID로 저장된 과거 순위 기록은 유지합니다.

## 현재 제한사항

- 최적 힌트 알고리즘은 3×3만 지원합니다.
- 순위는 서버가 아닌 로컬 JSON 파일에 저장됩니다.
- 로그인은 계정·비밀번호 인증이 아닌 로컬 ID 방식입니다.
- 모바일 실기기별 Safe Area와 해상도 검증은 추가 확인이 필요합니다.

## 기술 구성

- Unity 6000.5.3f1
- C#
- Unity UI
- Universal Render Pipeline 2D 템플릿
- Prefab 기반 UI 모듈
- JSON 로컬 기록 저장

주요 코드 역할:

- `PuzzleBoardModel`: 퍼즐 상태, 이동 가능 여부, 완성 판정
- `PuzzleGenerator`: 목표 상태에서 합법 이동을 수행해 풀 수 있는 보드 생성
- `StageCatalog` / `StageSelectionSession`: 스테이지 프리셋과 Scene 간 런타임 선택 전달
- `PuzzleBoardView`: 격자 배치와 최대 25개 Tile 재사용
- `GameFlowController`: 선택 설정 스냅샷, 게임 시작, 재시작, 힌트, 완료 및 화면 흐름
- `GameRecordRepository`: 로컬 JSON 기록 저장과 구형 기록 마이그레이션
- `RankingScreenController`: 스테이지별 기록 필터와 순위 정렬

## Scene 구조

### MainMenuScene

- MainMenuScreen
  - 3×3·4×4·5×5 스테이지 선택
- PlayerEntryPanel
- RankingScreen
- MainMenuController

### GameScene

- GameScreen
- RankingScreen
- ResultPopup
- GameFlowController
- GameTimer
- HintController

Build Settings 순서:

1. `Assets/_project/Scenes/MainMenuScene.unity`
2. `Assets/_project/Scenes/GameScene.unity`

## 주요 폴더

```text
Assets/_project/
├─ Prefabs/
│  ├─ Components/
│  ├─ Overlays/
│  ├─ Popups/
│  └─ Screens/
├─ Scenes/
└─ Scripts/
   ├─ Config/
   ├─ Core/
   ├─ Data/
   ├─ Editor/
   ├─ Puzzle/
   └─ UI/
```

## 실행 방법

1. Unity Hub에서 저장소 폴더를 프로젝트로 추가합니다.
2. Unity `6000.5.3f1`로 프로젝트를 엽니다.
3. `Assets/_project/Scenes/MainMenuScene.unity`를 엽니다.
4. Unity Editor의 Play 버튼을 누릅니다.
5. 로그인 후 3×3·4×4·5×5 중 하나를 선택하고 시작합니다.

## Git으로 받은 뒤 열기

`Library`, `Temp`, `Logs`, `UserSettings` 등의 자동 생성 폴더는 저장소에 포함되지 않습니다. 프로젝트를 처음 열면 Unity가 `Library`를 다시 생성하므로 시간이 걸릴 수 있습니다.

프로젝트를 열 때 패키지는 `Packages/manifest.json`과 `Packages/packages-lock.json`을 기준으로 복원됩니다.

## 향후 계획

- 스테이지별 난이도와 셔플 강도 조정
- 스테이지 완료 후 다음 단계 진행
- 모바일 실기기 UI 검증
- 필요할 경우 서버 기반 계정과 순위 시스템 검토
