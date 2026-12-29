# 2026-11-07 로컬 복원 후 하얀 화면 진단

- 사용자 보고: 시작 메뉴 실행 뒤 무응답처럼 보임. 화면 영역 지정 뒤 하얀 화면.
- 공식 v0.3.1 자체 포함 배포본을 C:\app\Magnifier.App.exe에 설치했으나 프로세스 Responding만으로 실제 UI 정상 판정을 할 수 없었음.
- 선택지는 앱에만 적용하는 `--software-rendering`. App.OnStartup에서 WPF RenderOptions.ProcessRenderMode=SoftwareOnly를 창 생성 전에 적용한다. 인수가 없으면 기존 렌더링 경로를 유지한다. 시스템 그래픽/보안 설정은 변경하지 않음.
- dotnet publish src/Magnifier.App/Magnifier.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -o artifacts/compat-software-rendering-win-x64 --nologo 성공.
- 설치 SHA-256 CCB67755A1DDB066B73BBCBAA3AD2D5436889BC0E8BA5BCEC0FED6FB70C76416, publish 산출물과 일치.
- 원본 보존: C:\app\backups\Magnifier-before-software-rendering-20261107.exe.
- 시작 메뉴 Magnifier (Pinte).lnk에 --software-rendering 추가, WindowStyle=1.
- 교체 전 Alt+F4 정상 종료, 교체 후 시작 창 스크린샷·텍스트 확인. 이후 네이티브 창 메타데이터에서 확대 렌즈 Visible=true 확인.
- 렌즈는 Computer Use list_windows/list_apps에 나타나지 않아 직접 캡처 확인하지 못함. 사용자의 실제 화면 확인 대기. 하얀 화면의 원인 확정 또는 해결로 기록하지 않는다.
