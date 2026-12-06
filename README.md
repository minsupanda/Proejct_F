# Proejct_F

Unity 6000.6.0f1 / 2D 전략 게임 프로토타입.

## 지금 확인할 기능

Unity 상단 **Project F → Open Gameplay → Play**.
침공 준비 중 일반 병사 한 명을 선택하고 **ISSUE SHIELD / 10 WOOD**를 누르면 그 병사가 받는 적의 타격 피해가 2 줄어듭니다. [민병 방패 사용법](Docs/Features/MilitiaShields.md)
**WOOD → BUILD LUMBER CAMP**로 나무 근처에 벌목소를 짓습니다. 목재 35와 유휴 주민 1명이 있으면 4초마다 주변 나무에서 목재를 최대 5만큼 채집합니다. [벌목소 사용법](Docs/Features/LumberCamp.md)
**WORKERS → FACILITY**를 누르면 전체·농장·벌목소 순으로 대상을 선택합니다. 식량 생산을 줄이고 벌목을 늘리려면 **FARMS → RELEASE -1**로 주민을 해제한 뒤 **LUMBER CAMPS → ASSIGN +1**로 옮기세요.
농장을 지으면 유휴 주민 1명을 자동으로 노동에 배치합니다. **WORKERS → RELEASE -1**로 해제하면 생산을 멈추고 주민을 병사 모집에 사용할 수 있습니다. **ASSIGN +1**로 다시 배치하면 남은 수확 시간부터 생산합니다. **HOUSING**의 IDLE / TRAIN / WORK는 유휴·훈련 예약·생산 노동 인원입니다.
오른쪽 **HOUSING → BUILD HOUSE**로 목재 35를 사용해 주거 4칸을 늘립니다. 준비 중 빈 주거와 식량이 있으면 20초마다 식량 2로 주민 1명이 입주합니다. **FOOD** 탭으로 농장 화면에 돌아갑니다. 초기 주민은 8명이며 병사 훈련마다 1명을 예약하고, 배치 시 병사로 전환합니다. 훈련 취소는 주민 예약도 돌려줍니다.
**BUILD FARM** → 빈 땅 클릭으로 목재 30을 소비해 농장을 짓습니다. 준비 단계에서 농장마다 8초에 식량 4를 생산하며 저장 상한은 200입니다. 침공·일시정지는 생산 시간을 보관합니다. **REMOVE BUILDING / REPAIR BUILDING**으로 농장과 방어벽을 철거·수리할 수 있습니다.
영주가 살아 있는 상태로 침공을 격퇴하면 성장 포인트 1개를 받습니다. 오른쪽 위 **MARTIAL**(영주 공격력 +2), **LEADERSHIP**(병력 상한 +1), **GOVERNANCE**(농장·벌목소의 회당 생산량 +1) 중 하나에 1포인트씩 투자하세요. 준비·격퇴 상태에서 가능하며 다음 차수까지 유지됩니다.
일반 병사는 적에게 실제 명중할 때 숙련도가 쌓입니다. 기본 5회에 공격력 +2, 15회에 +4이며, 선택 패널 마지막 줄에서 단계와 진행도를 확인합니다. 생존 병사는 다음 침공에도 유지하고 새 충원 병사는 0부터 시작합니다.
병사를 선택하고 **A를 누른 채 땅을 우클릭**하면 공격 이동합니다. 가까운 적과 싸운 뒤 원래 목적지로 계속 이동하며, 선택 패널의 **ADVANCE**에서 인원을 확인합니다. 일반 우클릭 명령이나 **S**로 대체·취소할 수 있습니다.
**Space** 또는 오른쪽 위 **PAUSE / SPACE**로 게임을 일시정지합니다. **Space / RESUME**으로 기존 명령과 남은 시간부터 이어갑니다. 정지 중에는 지도 명령·카메라·건설·훈련·침공 버튼을 사용할 수 없습니다.
훈련 중 **CANCEL / REFUND**를 누르면 훈련을 취소하고 처음 지불한 목재·식량을 전액 돌려받습니다. 준비 단계에서 사용할 수 있으며, 이미 배치된 병사는 유지됩니다.
병사를 선택하면 왼쪽 위 **상태 패널**에 선택 인원, 체력 합계, 이동·공격·채집·대기 명령 인원이 표시됩니다. 선택 해제 시 숨겨지며 체력과 명령 변화는 자동 반영됩니다.
병사를 선택한 뒤 지도 위에서 **Ctrl + 1~9**로 부대 번호를 저장하고 **1~9**로 다시 선택합니다. 기존 이동·공격·채집은 유지됩니다. 같은 번호에 다시 저장하면 구성원을 교체하고, 빈 선택을 저장하면 해당 번호를 비웁니다. 재시작하면 초기화됩니다.
병사를 선택하고 마우스를 지도 위에 둔 채 **S**를 누르면 이동·공격·목재 채집을 취소하고 정지합니다. 선택은 유지되며 이후 우클릭으로 다시 지휘할 수 있습니다.
**Shift + 좌클릭**으로 아군을 선택에 추가하거나 빼고, **Shift + 드래그**로 범위 안 아군을 추가합니다. 기존 병사의 명령은 유지되며, 일반 클릭·드래그는 선택을 교체합니다.
**SET RALLY** → 빈 땅 좌클릭으로 훈련소 집결 지점을 지정합니다. 이후 훈련이 끝난 병사는 깃발로 이동합니다. **CLEAR RALLY**로 해제하며, 지정 중 우클릭/Esc는 취소입니다. 준비 단계에 설정할 수 있고 이미 나온 병사의 명령은 유지합니다.
**TRAIN SOLDIER**로 목재 20·식량 4를 소비하면 준비 시간 5초 후 왼쪽 훈련소에서 병사 한 명이 나옵니다. 기본 생존 아군 상한은 8명입니다. 새 병사도 선택·이동·공격·채집할 수 있습니다.
초기 식량은 0이므로 농장을 지어 첫 수확을 받은 뒤 병력을 충원합니다. 훈련 중에는 식량 환불 공간을 창고에 확보합니다.
한 번에 한 명씩 훈련하며, 침공 중에는 남은 시간을 보관했다가 다음 준비 단계에서 이어갑니다.
아군을 선택하고 왼쪽 위 나무를 **우클릭**하면 접근해 **2초마다 목재 5**를 채집합니다. 나무마다 40씩 있으며, 채집은 침공 시작 전까지 가능합니다.
**BUILD WALL**을 눌러 목재로 방어벽을 짓습니다. 초록 위치를 좌클릭해 배치하고 우클릭/Esc로 건설을 취소합니다.
**REMOVE BUILDING**을 누르고 주황색으로 표시된 벽을 좌클릭하면 철거·목재 환급을 받습니다. 침공 시작 전까지 방어선을 다시 배치할 수 있습니다.
**REPAIR BUILDING**로 손상된 벽을 가리키고 좌클릭하면 표시된 목재를 소비해 완전히 수리합니다. 준비 단계에서 사용할 수 있으며, 기본 체력 30/60 벽의 수리 비용은 5입니다. 손상된 벽을 철거할 때도 남은 체력에 비례해 환급합니다.
아군을 좌클릭·드래그로 선택하고 적을 우클릭하면 공격합니다. 땅을 우클릭하면 이동합니다.
화면 아래 **START INVASION**을 누르면 생존 아군(영주 포함) 1명당 식량 1을 배급하고 포탈에서 몬스터가 등장합니다. 식량이 부족해도 침공은 진행되며 해당 방어전의 아군 공격력이 75~100%로 정해집니다. 오른쪽 **ARMY SUPPLY**에서 필요 식량과 예상 비율을 확인하세요.
벽에는 체력 60이 있으며, 몬스터가 전방의 벽을 공격하면 **BREAK WALL**로 표시됩니다. 체력이 0이 되면 환급 없이 파괴되고 길이 열립니다.
아군에게 직접 공격 명령을 내려 격퇴합니다. **NEXT ROUND**를 누르면 체력·목재·나무 잔량·벽을 유지하며 다음 침공을 준비합니다. 채집·건설·철거를 다시 하고 **START INVASION**으로 진행합니다.
기본 **3차 침공(3명 → 4명 → 5명)**을 모두 막거나 패배하면 **RESTART**로 처음부터 다시 시작합니다.

- [방어전 병력 보급 사용법과 검증](Docs/Features/ArmySupply.md)
- [주민의 농장 노동 배치 사용법과 검증](Docs/Features/ProductionLabor.md)
- [주택 건설·인구·주민 징집 사용법과 검증](Docs/Features/HousingPopulation.md)
- [병력 충원 식량 비용·환불 사용법과 검증](Docs/Features/RecruitmentFood.md)
- [농장 건설·식량 생산 사용법과 검증](Docs/Features/FarmProduction.md)
- [아군 공격 이동 사용법과 검증](Docs/Features/AttackMove.md)
- [병사 전투 숙련도 사용법과 검증](Docs/Features/SoldierProficiency.md)
- [영주 성장 포인트 사용법과 검증](Docs/Features/LordGrowth.md)
- [일시정지·재개 사용법과 검증](Docs/Features/GamePause.md)
- [훈련 취소·목재 환불 사용법과 검증](Docs/Features/RecruitmentCancel.md)
- [선택 병사 상태 패널 사용법과 검증](Docs/Features/SelectionStatus.md)
- [부대 번호 저장·호출 사용법과 검증](Docs/Features/ControlGroups.md)
- [선택 병사 정지 명령 사용법과 검증](Docs/Features/StopCommand.md)
- [Shift 추가·해제 선택 사용법과 검증](Docs/Features/AdditiveSelection.md)
- [훈련소 집결 지점 사용법과 검증](Docs/Features/RecruitmentRally.md)
- [방어벽 수리·손상별 환급 사용법과 검증](Docs/Features/WallRepair.md)
- [병력 충원 사용법과 검증](Docs/Features/UnitRecruitment.md)
- [반복 침공·다음 차수 준비 사용법과 검증](Docs/Features/InvasionRounds.md)
- [목재 채집·추가 건설 사용법과 검증](Docs/Features/WoodGathering.md)
- [목재 소비·방어벽 건설 사용법과 검증](Docs/Features/WallBuilding.md)
- [방어벽 철거·목재 환급 사용법과 검증](Docs/Features/WallDemolition.md)
- [방어벽 체력·몬스터 벽 공격 사용법과 검증](Docs/Features/WallCombat.md)
- [포탈 생성·첫 침공 사용법과 검증](Docs/Features/PortalInvasion.md)
- [적 자동 탐지·교전·복귀 사용법과 검증](Docs/Features/EnemyAI.md)
- [기본 근접 전투 사용법과 검증](Docs/Features/BasicCombat.md)
- [개발 진행·사용자 확인·브랜치 운영](Docs/DevelopmentProgress.md)
- [통합 기획서 원문](Docs/Design/GameConcept.md)
- [Unity 프로젝트 구조](Docs/AI/UnityProjectContext.md)

기능별 구현·검증·커밋·병합 후 다음 기능을 이어갑니다. 전체 남은 범위는 [완성 계획](Docs/Design/CompletionPlan.md)에 기록합니다.
