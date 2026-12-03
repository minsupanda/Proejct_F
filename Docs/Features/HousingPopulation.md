# 주택과 영지 인구

상태: 구현·검증 완료. 브랜치 `codex/housing-population`, 기준 main `4d4cb00`.

## 플레이 규칙

초기 주민 8명과 방어 병력 4명이 기본 주거 12칸을 사용합니다. 오른쪽 HOUSING 탭의 BUILD HOUSE로 목재 35를 지불하고 주택을 배치하면 주거가 4칸 늘어납니다. FOOD 탭은 기존 농장 화면입니다. 두 화면은 같은 공간을 사용해 병영 출구와 지도 선택을 가리지 않습니다. 준비 중 빈 주거와 식량이 있으면 20초마다 식량 2를 사용해 주민 1명이 입주합니다. 식량이 없거나 주거가 가득 차면 기다립니다. 일시정지·전투 중에는 입주가 진행되지 않습니다.

병사 훈련에는 기존 목재 20·식량 4와 함께 주민 1명이 필요합니다. 훈련 중에는 주민을 예약해 중복 사용을 막고, 배치가 끝나면 주민 1명을 병사 1명으로 전환합니다. 훈련 취소는 주민 예약과 원래 자원 결제를 함께 반환합니다. 훈련 중인 주민도 주거를 사용합니다. 군대 지휘 상한은 주거 수와 별도로 적용합니다.

주택은 농장·방어벽과 같은 배치 충돌·적 공격·수리·철거 규칙을 사용합니다. 철거·파괴 시 주거만 줄어듭니다. 이미 살던 주민은 사라지지 않으며 수용량을 초과하면 추가 입주가 중단됩니다. 사망한 병력은 인구에서 빠집니다. 재시작은 초기 인구와 빈 건설 상태로 돌아갑니다.

## 설계와 유지보수

원본 기획 3·8·32장의 주거·인구·징집 연결을 현재 방어전에 적용한 단계입니다. 초기 수치와 입주 주기는 임시 밸런스이며 `PopulationSettings`에서 조정합니다. 자동 입주는 초기 영지 유입 모델입니다. 난민 세력·행복도·노동 배치·일일 식량 소비·캠페인 저장은 후속 기능입니다.

`EstatePopulation`은 주민·훈련 예약·주거를 소유하고, 병력 수는 기존 침공 명부에서 조회합니다. `HouseBuilding`은 구입 시 정한 수용량을 등록·해제합니다. 주택을 비활성화했다 켜도 중복 등록되지 않습니다. 설정 변경이 기존 주택 수용량을 바꾸지 않습니다. `UnitRecruitment`의 결제와 배치 잠금 안에서 주민 예약을 처리하며, 자원·주민·병력 상태를 확정한 뒤 변경 알림을 냅니다.

주택 설치는 기존 `WallConstruction`과 `WallPlacementController`를 확장했습니다. 기존 방어벽·농장 공개 진입점과 저장 필드는 유지했습니다. 매 프레임 씬 검색은 없으며 주거 총합은 등록 시 갱신하고 병력 변화 확인은 0.25초 간격입니다. 화면 문구는 이벤트와 표시 초 변화에 맞춰 갱신합니다.

설치 메뉴: `Project F > Setup > Add Housing And Population`. 저장된 BasicCombat·Play 중지 상태에서 실행하며 중복 설치를 막습니다. 설정 메뉴: `Project F > Select Population Settings`.

## 이미지

주택 이미지는 내장 이미지 생성 도구로 제작한 투명 배경 원본 `Assets/ProjectF/Art/Cottage.png`를 사용합니다. 기존 농장 이미지를 화풍 참고로 사용했습니다. Unity에서는 최대 512, 밉맵·Read/Write 해제, 압축, 기존 공용 스프라이트 재질을 사용합니다. 생성 원본: `C:/Users/minsu/.codex/generated_images/01a0f258-d84e-7740-aa7c-ed744c5c706c/exec-3c165406-1f0f-4329-b48a-1d33d8945324.png`. 프로젝트 내 원본 및 프롬프트 보관: `Logs/Housing/Cottage.png`, `Logs/HousingArtPrompt.md`.

프롬프트:

> Use case: stylized-concept. Asset type: standalone 2D medieval settlement HOUSE building sprite for a Unity strategy game. The attached wheat farm is a STYLE REFERENCE ONLY: match its warm hand-painted game-art outlines, earthy wood, golden straw, soft upper-left lighting and slightly elevated orthographic view. Generate one NEW modest timber-and-plaster cottage with a thatched roof, wooden door and two small windows, a small stone doorstep and a compact square earth footprint. No farm or crops, no characters, no text, no UI, no outer frame, no large cast shadow. Center the entire single house with consistent padding, readable silhouette at 64 pixels, square canvas, genuinely transparent background outside the house and its small footprint. Roof and front wall both visible, straight horizontal facade, not diamond isometric. Preserve clear separable building edges.

## 검증

전용 PlayMode 16개 통과(8.68초): 주거 비용·중복 등록 방지·설정 스냅샷, 입주 조건과 상한, 자원 알림 시 인구 확정, 주민 훈련 예약·환불·병사 전환, 주민 소진, 주택 파괴·수리·철거, 일시정지·전투·비활성화, 실제 탭·배치 버튼, 재시작, 설정 범위, 농장 수확→입주→병사 전환. 증거: `Logs/population-tests-targeted-final.json` 및 XML.

첫 전체 검사에서 왼쪽 인구 패널이 기존 부대 선택/이동을 가리는 문제를 발견했습니다. 패널을 오른쪽 FOOD/HOUSING 탭으로 통합해 병영과 지도 공간을 복구했습니다. 검사 좌표를 바꾸어 문제를 숨기지 않았습니다. 수정 후 전체 339개 검사 통과(363.10초), 실패·건너뜀 0. `Logs/population-tests-full-final.xml`, XML에서 추출한 `Logs/population-tests-full-final-summary.json`. 실제 화면 및 Windows 실행 파일 검증도 아래와 같이 완료했습니다.

2026-12-03 실제 Play에서 기본 비용·시간 설정으로 주택과 농장을 건설하고 영주가 나무를 채집하도록 지시했습니다. 농장 수확으로 주민이 입주하고, 병사 훈련 예약 1→취소 0→재훈련→병력 4→5를 확인했습니다. 화면 확인 시 추가 입주를 포함해 주민 9·병력 5·총인구 14/주거 16, 훈련 예약 0입니다. 프레임 진행과 실행 콘솔 오류·경고 0, 누락 스크립트 0, 주택 텍스처 512·Read/Write 해제, 설치 메뉴 중복 방지도 확인했습니다. `Logs/population-live-final.json`, `Logs/population-play-console.json`, `Logs/population-play.png`.

Windows x64 빌드 성공(33.367초, 133,471,290바이트), 오류 0·기존 경고 501개(고유 메시지 56종, 보급 기능 빌드 대비 변화 없음). 실행 파일의 12초 시작 검사에서 프로세스 유지와 엔진·입력 초기화, 오류 0을 확인했습니다. `Logs/population-build-final.json`, `Logs/population-player-final.json`. 마지막 코드 보완은 설치 메뉴의 Undo 기록을 저장 전에 확정하는 에디터 전용 수정이며, 이후 컴파일·실제 Play·빌드까지 확인했습니다. BasicCombat 저장 완료·Play 중지 상태입니다.
