using System.Collections.Generic;

namespace Magnifier.App.Localization;

// Input state, input failure and MainWindow status messages. One line per message keeps the four
// languages together; Relay_<name> covers every Magnifier.Core.RelayMessage value.
// zh-Hans/ja entries are a first machine-quality pass, not yet native-reviewed.
internal static partial class Strings
{
    internal static IReadOnlyCollection<string> MessageKeys => Messages.Keys;

    private static readonly Dictionary<string, (string Ko, string En, string ZhHans, string Ja)> Messages = new()
    {
        ["Lens_InputHalted_Title"] = ("조작이 꺼져 있습니다", "Input is off", "操作已关闭", "操作はオフです"),
        ["Lens_InputHalted_Retrying"] = ("입력 연결을 기다리는 중입니다", "Waiting for the input connection", "正在等待输入连接", "入力接続を待っています"),
        ["Lens_InputHalted_Resume"] = ("조작 다시 켜기", "Turn input back on", "重新开启操作", "操作を再開"),
        ["Lens_InputHalted_Resume_Tooltip"] = ("이 렌즈에서 클릭과 드래그를 다시 전달합니다", "Send clicks and drags from this lens again", "重新传递此镜头中的点击和拖动", "このレンズのクリックとドラッグを再び送ります"),

        // Quotes the settings checkbox (Capture_CheckboxLabel); a test keeps the two in step.
        ["Lens_SelfCover"] = ("렌즈에 가려진 부분입니다. 렌즈를 옮기면 보입니다. 설정에서 ‘앱 창을 화면 캡처에서 숨기기’를 켜면 겹쳐도 보이지만, 화면 녹화와 공유에는 렌즈가 나오지 않습니다.",
            "The lens is covering this part. Move the lens to see it. Turning on ‘Hide app windows from screen capture’ in Settings also shows it, but the lens will no longer appear in screen recordings or sharing.",
            "此部分被镜头遮住。移动镜头即可看到。在设置中开启“屏幕捕获时隐藏应用窗口”后，重叠时也能看到，但镜头不会出现在屏幕录制和共享中。",
            "この部分はレンズに隠れています。レンズを動かすと見えます。設定で「アプリのウィンドウを画面キャプチャで非表示にする」をオンにすると重なっていても見えますが、画面の録画や共有にレンズは映りません。"),

        ["Relay_ViewOnly"] = ("보기 · 실제 입력 꺼짐", "View only · real input off", "仅查看 · 实际输入已关闭", "表示のみ · 実際の入力はオフ"),
        ["Relay_LayoutChanging"] = ("배치 변경 · 조작 자동 재개 대기", "Layout changed · input resumes automatically", "布局已更改 · 操作将自动恢复", "配置を変更 · 操作は自動で再開します"),
        ["Relay_HookThreadPreparing"] = ("입력 연결을 새로 준비합니다 · 끝나면 자동으로 켜집니다", "Preparing a new input connection · input turns on when ready", "正在准备新的输入连接 · 完成后自动开启", "入力接続を準備中 · 完了後に自動でオンになります"),
        ["Relay_InputOn"] = ("조작 켜짐 · 렌즈 안으로 이동하세요", "Input on · move into the lens", "操作已开启 · 请移入镜头", "操作オン · レンズの中へ移動してください"),
        ["Relay_WaitingForReleaseAndFrame"] = ("버튼 해제와 최신 화면을 기다린 뒤 자동 재개합니다", "Resumes after the button is released and a new frame arrives", "等待松开按键并获取最新画面后自动恢复", "ボタンを離し、最新の画面を受け取ると自動で再開します"),
        ["Relay_HookInstallFailed"] = ("입력 연결 실패 · 조작을 멈췄습니다", "Could not connect to input · input stopped", "输入连接失败 · 操作已停止", "入力接続に失敗 · 操作を停止しました"),
        ["Relay_HookRetrying"] = ("입력 연결이 계속 끊겨 조작을 멈췄습니다 · 30초마다 다시 연결합니다", "The input connection keeps dropping, so input is paused · retrying every 30 seconds", "输入连接反复中断，操作已暂停 · 每30秒重试", "入力接続が何度も切れたため操作を停止しました · 30秒ごとに再接続します"),
        ["Relay_HookThreadReady"] = ("입력 연결 준비됨 · 조작 자동 재개", "Input connection ready · input resumes automatically", "输入连接已就绪 · 操作自动恢复", "入力接続の準備完了 · 操作を自動で再開します"),
        ["Relay_HookRecovering"] = ("입력 연결이 끊겨 다시 연결합니다", "The input connection dropped · reconnecting", "输入连接中断 · 正在重新连接", "入力接続が切れたため再接続します"),
        ["Relay_HookWaitingForRelease"] = ("입력 연결 끊김 · 버튼을 놓기를 기다립니다", "Input connection dropped · waiting for the button to be released", "输入连接中断 · 等待松开按键", "入力接続が切れました · ボタンを離すのを待っています"),
        ["Relay_HookReconnecting"] = ("입력 연결이 끊겨 버튼을 해제하고 다시 연결합니다", "Input connection dropped · button released, reconnecting", "输入连接中断 · 已松开按键并重新连接", "入力接続が切れたためボタンを解除して再接続します"),
        ["Relay_TimerInstallFailed"] = ("입력 준비 실패 · 조작을 멈췄습니다", "Input setup failed · input stopped", "输入准备失败 · 操作已停止", "入力の準備に失敗 · 操作を停止しました"),
        ["Relay_RelayClosed"] = ("입력 전달 종료", "Input relay closed", "输入传递已结束", "入力の中継を終了しました"),
        ["Relay_EscapePressed"] = ("Esc를 눌러 보기로 바꿨습니다", "Esc pressed · switched to view only", "按下 Esc · 已切换为仅查看", "Escで表示のみに切り替えました"),
        ["Relay_QueuePostFailed"] = ("입력을 전달하지 못해 조작을 멈췄습니다", "Input could not be passed on · input stopped", "无法传递输入 · 操作已停止", "入力を渡せなかったため操作を停止しました"),
        ["Relay_StateCheckFailed"] = ("입력 상태 확인 실패", "Input state check failed", "输入状态检查失败", "入力状態の確認に失敗しました"),
        ["Relay_FrameWaiting"] = ("화면 갱신 대기 · 조작 자동 재개 대기", "Waiting for a new frame · input resumes automatically", "等待画面更新 · 操作将自动恢复", "画面の更新待ち · 操作は自動で再開します"),
        ["Relay_CaptureLost"] = ("원본 창이 누름을 놓쳐 조작을 멈췄습니다", "The source window lost the press · input stopped", "源窗口丢失了按下状态 · 操作已停止", "元のウィンドウが押下を失ったため操作を停止しました"),
        ["Relay_DesktopChanged"] = ("보안 화면·잠금 화면으로 바뀜 · 돌아오면 자동 재개", "Security or lock screen is open · input resumes when you return", "已切换到安全或锁定屏幕 · 返回后自动恢复", "セキュリティ画面またはロック画面 · 戻ると自動で再開します"),
        ["Relay_ButtonReleased"] = ("버튼 해제됨 · 조작 자동 재개 대기", "Button released · input resumes automatically", "按键已松开 · 操作将自动恢复", "ボタン解除 · 操作は自動で再開します"),
        ["Relay_EdgeReleased"] = ("렌즈 가장자리에서 버튼 해제 · 조작 자동 재개 대기", "Button released at the lens edge · input resumes automatically", "在镜头边缘松开按键 · 操作将自动恢复", "レンズの端でボタンを解除 · 操作は自動で再開します"),
        ["Relay_UnsupportedButton"] = ("이 조작은 아직 직접 전달하지 않습니다 · 버튼 해제 후 자동 재개", "This action is not relayed yet · input resumes after release", "暂不支持直接传递此操作 · 松开后自动恢复", "この操作はまだ直接送れません · ボタンを離すと再開します"),
        ["Relay_InputFailed"] = ("입력 실패", "Input failed", "输入失败", "入力に失敗しました"),
        ["Relay_SequenceCompleted"] = ("입력 완료 · 조작 자동 재개", "Input done · input resumes automatically", "输入完成 · 操作自动恢复", "入力完了 · 操作を自動で再開します"),
        ["Relay_Arriving"] = ("원본 도착 · 누르기 전 대기", "At the source · waiting to press", "已到达源位置 · 等待按下", "元の位置に到着 · 押す前の待機"),
        ["Relay_Pressing"] = ("입력 중 · 가장자리로 이동하면 중지", "Pressing · moving to the edge stops it", "正在输入 · 移到边缘会停止", "入力中 · 端へ移動すると停止します"),
        ["Relay_Recovering"] = ("버튼 해제됨 · 원본 위치 유지", "Button released · staying at the source", "按键已松开 · 保持在源位置", "ボタン解除 · 元の位置を維持"),
        ["Relay_BetweenGestures"] = ("커서 복귀 · 다음 입력 대기", "Pointer returned · waiting for the next input", "指针已返回 · 等待下一次输入", "カーソル復帰 · 次の入力を待機"),
        ["Relay_InputWaiting"] = ("입력 대기", "Waiting for input", "等待输入", "入力待ち"),

        ["Relay_FaultPreviousButtonHeld"] = ("이전 버튼이 아직 눌려 있습니다", "the previous button is still held", "上一个按键仍被按住", "前のボタンがまだ押されています"),
        ["Relay_FaultQueueFull"] = ("기다리는 클릭이 너무 많습니다", "too many clicks are waiting", "等待处理的点击过多", "待機中のクリックが多すぎます"),
        ["Relay_FaultDragQueueFull"] = ("기다리는 드래그 이동이 너무 많습니다", "too many drag moves are waiting", "等待处理的拖动过多", "待機中のドラッグ移動が多すぎます"),
        ["Relay_FaultPrepareCancelled"] = ("원본 위치로 이동하지 못했습니다", "could not move to the source position", "无法移动到源位置", "元の位置へ移動できませんでした"),
        ["Relay_FaultCursorMoved"] = ("누르기 전에 커서 위치가 바뀌었습니다", "the pointer moved before the press", "按下前指针位置已改变", "押す前にカーソルの位置が変わりました"),
        ["Relay_FaultPressCancelled"] = ("누름이 취소되었습니다", "the press was cancelled", "按下已取消", "押下が取り消されました"),
        ["Relay_FaultReleaseRefused"] = ("Windows가 버튼 해제를 받지 않았습니다. 다시 시도하세요", "Windows did not accept the button release. Try again", "Windows 未接受松开按键。请重试", "Windowsがボタン解除を受け付けませんでした。もう一度お試しください"),
        ["Relay_FaultThreadUnavailable"] = ("입력 처리 부분이 응답하지 않습니다", "the input worker is not responding", "输入处理线程没有响应", "入力処理が応答しません"),
        ["Relay_FaultPointerUnreadable"] = ("포인터 위치를 읽지 못했습니다", "could not read the pointer position", "无法读取指针位置", "ポインター位置を読み取れませんでした"),
        ["Relay_FaultLensSurface"] = ("렌즈 창의 입력 통과 설정에 실패했습니다", "could not make the lens window click-through", "无法设置镜头窗口的点击穿透", "レンズウィンドウのクリック透過を設定できませんでした"),
        ["Relay_FaultInputRefused"] = ("Windows가 입력을 받지 않았습니다. 대상 창의 권한이 더 높을 수 있습니다", "Windows did not accept the input. The target window may have higher privileges", "Windows 未接受输入。目标窗口的权限可能更高", "Windowsが入力を受け付けませんでした。対象ウィンドウの権限が高い可能性があります"),
        ["Relay_FaultWindows"] = ("Windows 오류", "Windows error", "Windows 错误", "Windowsエラー"),
        ["Relay_ReleaseRetryNeeded"] = ("버튼 해제를 다시 시도해야 합니다", "the button release must be retried", "需要重新尝试松开按键", "ボタン解除の再試行が必要です"),

        ["MainWindow_Reason_LensHide"] = ("렌즈 숨김 · 실제 입력 해제", "Lens hidden · real input released", "镜头已隐藏 · 实际输入已释放", "レンズを隠しました · 実際の入力を解除"),
        ["MainWindow_Error_CollapseIcon"] = ("렌즈 펼치기 아이콘을 표시하지 못했습니다.", "Could not show the icon that reopens the lens.", "无法显示展开镜头的图标。", "レンズを開くアイコンを表示できませんでした。"),
        ["MainWindow_Status_LensHideFailed_Format"] = ("렌즈 숨김 실패 · 계속 표시합니다: {0}", "Could not hide the lens · it stays visible: {0}", "隐藏镜头失败 · 将继续显示：{0}", "レンズを隠せませんでした · 表示を続けます: {0}"),
        ["MainWindow_Status_LensHideResumeFailed_Format"] = ("렌즈 숨김 실패 후 조작 재개 실패: {0}", "Could not resume input after hiding failed: {0}", "隐藏失败后无法恢复操作：{0}", "レンズを隠せず、操作も再開できませんでした: {0}"),
        ["MainWindow_Reason_LensExpandFailed"] = ("렌즈 펼치기 실패 · 실제 입력 해제", "Could not reopen the lens · real input released", "展开镜头失败 · 实际输入已释放", "レンズを開けませんでした · 実際の入力を解除"),
        ["MainWindow_Status_LensExpandFailed_Format"] = ("렌즈 펼치기 실패: {0}", "Could not reopen the lens: {0}", "展开镜头失败：{0}", "レンズを開けませんでした: {0}"),
        ["MainWindow_Reason_RegionSettingsOpen"] = ("크기·비율 설정 · 조작 일시 중지", "Size and ratio settings · input paused", "大小和比例设置 · 操作已暂停", "サイズ・比率の設定 · 操作を一時停止"),
        ["MainWindow_Reason_RegionSettingsFailed_Format"] = ("크기·비율 설정 실패: {0}", "Size and ratio settings failed: {0}", "大小和比例设置失败：{0}", "サイズ・比率の設定に失敗: {0}"),
        ["MainWindow_Reason_RegionSettingsClose"] = ("크기·비율 설정 닫기 · 새 화면 확인 뒤 조작 자동 재개", "Size and ratio settings closed · input resumes after a new frame", "大小和比例设置已关闭 · 获取新画面后自动恢复操作", "サイズ・比率の設定を閉じました · 新しい画面の確認後に再開します"),
        ["MainWindow_Reason_AppSettingsOpen"] = ("앱 설정 · 조작 일시 중지", "App settings · input paused", "应用设置 · 操作已暂停", "アプリ設定 · 操作を一時停止"),
        ["MainWindow_Reason_AppSettingsFailed_Format"] = ("앱 설정 실패: {0}", "App settings failed: {0}", "应用设置失败：{0}", "アプリ設定に失敗: {0}"),
        ["MainWindow_Reason_AppSettingsClose"] = ("앱 설정 닫기 · 새 화면 확인 뒤 조작 자동 재개", "App settings closed · input resumes after a new frame", "应用设置已关闭 · 获取新画面后自动恢复操作", "アプリ設定を閉じました · 新しい画面の確認後に再開します"),
        ["MainWindow_Status_SettingsSessionOnly"] = ("설정 저장에 실패해 이번 실행에만 적용합니다.", "Settings could not be saved and apply to this session only.", "设置保存失败，仅在本次运行中生效。", "設定を保存できなかったため、今回の実行にのみ適用します。"),
        ["MainWindow_Status_CaptureExclusionFailed_Format"] = ("화면 캡처 숨김 설정 적용 실패: {0}", "Could not apply the hide-from-capture setting: {0}", "无法应用截屏隐藏设置：{0}", "画面キャプチャ非表示の設定を適用できませんでした: {0}"),
        ["MainWindow_Reason_ModalResumeFailed"] = ("설정 종료 뒤 조작 재개 실패 · 입력 해제", "Could not resume input after settings · input released", "关闭设置后无法恢复操作 · 输入已释放", "設定終了後に操作を再開できませんでした · 入力を解除"),
        ["MainWindow_Status_ReleaseRetry_Format"] = ("입력 해제 재시도 필요: {0}", "The input release must be retried: {0}", "需要重新尝试释放输入：{0}", "入力解除の再試行が必要です: {0}"),
        ["MainWindow_Status_ResumeFailed_Format"] = ("조작 재개 준비 실패 · 입력을 껐습니다: {0}", "Could not prepare to resume · input turned off: {0}", "恢复操作的准备失败 · 已关闭输入：{0}", "操作再開の準備に失敗 · 入力をオフにしました: {0}"),
        ["MainWindow_Error_IndicatorUnavailable"] = ("표시창을 준비하지 못했습니다.", "The indicator window is not ready.", "指示窗口未准备好。", "表示ウィンドウを準備できませんでした。"),
        ["MainWindow_Status_IndicatorHidden_Format"] = ("원본 윤곽선을 숨겼습니다: {0}", "The source outline was hidden: {0}", "已隐藏源区域轮廓：{0}", "元の領域の枠線を隠しました: {0}"),
        ["MainWindow_Status_IndicatorFailed_Format"] = ("원본 윤곽선 표시 실패: {0}", "Could not show the source outline: {0}", "无法显示源区域轮廓：{0}", "元の領域の枠線を表示できませんでした: {0}"),
        ["MainWindow_Reason_SourceEditOpen"] = ("원본 영역 편집 · 실제 입력 해제", "Editing the source area · real input released", "正在编辑源区域 · 实际输入已释放", "元の領域を編集中 · 実際の入力を解除"),
        ["MainWindow_Reason_SourceEditOpenFailed_Format"] = ("영역 편집 시작 실패: {0}", "Could not start editing the area: {0}", "无法开始编辑区域：{0}", "領域の編集を開始できませんでした: {0}"),
        ["MainWindow_Reason_SourceEditDone"] = ("영역 편집 완료 · 버튼 해제와 새 화면 뒤 자동 재개", "Area updated · input resumes after release and a new frame", "区域编辑完成 · 松开按键并获取新画面后自动恢复", "領域の編集完了 · ボタン解除と新しい画面の後に再開します"),
        ["MainWindow_Reason_SourceEditDoneFailed_Format"] = ("영역 편집 완료 실패: {0}", "Could not finish editing the area: {0}", "无法完成区域编辑：{0}", "領域の編集を完了できませんでした: {0}"),

        ["Timing_Error_ReadFailed_Format"] = ("타이밍 프로필 읽기 실패 · 기준값 사용: {0}", "Could not read the timing profile · using defaults: {0}", "无法读取时序配置 · 使用默认值：{0}", "タイミング設定を読み取れません · 既定値を使用: {0}"),
        ["Timing_Error_Empty"] = ("타이밍 프로필이 비어 있음 · 기준값 사용", "The timing profile is empty · using defaults", "时序配置为空 · 使用默认值", "タイミング設定が空です · 既定値を使用"),
        ["Timing_Error_Version_Format"] = ("지원하지 않는 타이밍 프로필 버전 {0} · 기준값 사용", "Unsupported timing profile version {0} · using defaults", "不支持的时序配置版本 {0} · 使用默认值", "未対応のタイミング設定バージョン {0} · 既定値を使用"),
        ["Timing_Error_Range"] = ("타이밍 프로필 값이 허용 범위를 벗어남 · 기준값 사용", "Timing profile values are out of range · using defaults", "时序配置的值超出范围 · 使用默认值", "タイミング設定の値が範囲外です · 既定値を使用"),
        ["Timing_Error_Damaged"] = ("타이밍 프로필 손상 · 기준값 사용", "The timing profile is damaged · using defaults", "时序配置已损坏 · 使用默认值", "タイミング設定が壊れています · 既定値を使用"),
    };
}
