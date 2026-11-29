# Magnifier

마우스만 사용하는 사람이 Windows 화면을 확대해 정밀하게 클릭·드래그하고, 마우스만으로 원래 화면에 복귀하도록 돕는 범용 .NET 9 WPF 데스크톱 앱이다.

이 파일은 프로젝트의 단일 canonical instruction source다. 상세 현재 상태와 설계는 `rules/` 및 `doc/`를 따른다. 경쟁하는 authoritative `AGENTS.md`는 만들지 않는다.

## 절대 기준

- 모든 변경은 `doc/INTENT.md`의 사용자 문제와 수락 기준에 연결한다.
- 코드 한 파일은 500줄을 넘기기 전에 역할 기준으로 분리하고, 문서는 8KB를 넘기기 전에 세부 문서로 분리한다.
- UI는 Win32 입력 주입이나 화면 캡처를 직접 호출하지 않는다. 해당 동작은 별도 Infrastructure 경계로 둔다.
- 진입 창에서는 실제 입력을 꺼 둔다. 사용자가 확대를 열면 조작을 요청하고, 창·영역·배율 조절이나 경계 이탈 뒤에는 버튼 해제·최신 화면을 확인해 자동 재개한다. 명시적 중지·복귀·닫기·입력 실패는 요청을 끄며 반드시 release로 끝난다.

## 폴더 맵

- `src/` — WPF 앱과 이후 Core·Infrastructure 프로젝트
- `doc/` — 제품 의도와 워크플로 템플릿
- `rules/` — 현재 개발 상태·결정·로드맵
- `docs/diagrams/` — 흐름·상태 다이어그램 인덱스
- `notes/` — 계획과 실행 근거

## 인덱스

- 제품 의도와 수락 기준: `doc/INTENT.md`
- 아키텍처와 파일 소유권: `rules/dev-arch.md`
- 재개 지점: `rules/dev-context.md`
- 현재 진행과 로드맵: `rules/dev-progress.md`, `rules/dev-roadmap.md`
- 결정: `rules/dev-decisions.md`
- 다이어그램: `docs/diagrams/README.md`

## 명령어

```powershell
dotnet build Magnifier.slnx --nologo
dotnet test Magnifier.slnx --nologo
```

## 실제 실행본·교체

- 사용자가 항상 여는 정본은 시작 메뉴 바로 가기 `C:\Users\user\AppData\Roaming\Microsoft\Windows\Start Menu\Programs\Magnifier.App.exe - 바로 가기.lnk`(포맷 전 기록, 이 PC에 없음)(지금 시작 메뉴에는 `Magnifier (Pinte).lnk`가 있으나 대상 미확인)이며, 현재 대상 실행 파일은 `C:\app\Magnifier.App.exe`다.
- 빌드·실행·UI 검증·교체를 요청받으면 Debug 출력만으로 정본을 판단하지 않는다. 위 바로 가기 대상과 `C:\app\Magnifier.App.exe`가 같은 파일을 가리키는지 먼저 확인·보고한다. 실행 중이라 교체가 막히면(전역 지침) 다시 묻지 않고 해당 프로세스를 종료한 뒤 교체·재시작까지 마치고 결과만 보고한다.

## 경계

- 대상 앱별 브러시·레이어·색상 제어는 추가하지 않는다. 대신 범용 좌표·드래그 보조에 집중한다.
- 주력은 확대 화면의 실시간 직접 클릭·드래그와 마우스 전용 복귀다. A→B 단일 직선 획은 보조 기능이며 자유 경로 매크로 재생은 추가하지 않는다. Esc는 추가 취소 수단이다.
