using System.ComponentModel;
using System.Text.RegularExpressions;
using Magnifier.App.Localization;
using Magnifier.Core;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Magnifier.App.Tests;

[TestClass]
public sealed class RelayTextTests
{
    private static readonly AppLanguage[] Languages = [AppLanguage.Ko, AppLanguage.En, AppLanguage.ZhHans, AppLanguage.Ja];

    [TestMethod]
    public void EveryRelayMessage_HasTextInEveryLanguage()
    {
        foreach (var message in Enum.GetValues<RelayMessage>().Where(value => value != RelayMessage.None))
            foreach (var language in Languages)
                Assert.AreNotEqual($"Relay_{message}", Strings.Get(language, $"Relay_{message}"), $"{language} {message}");
    }

    [TestMethod]
    public void Messages_AreTranslatedAndKeepTheirPlaceholders()
    {
        foreach (var key in Strings.MessageKeys)
        {
            var korean = Strings.Get(AppLanguage.Ko, key);
            foreach (var language in Languages)
            {
                var text = Strings.Get(language, key);
                Assert.IsFalse(string.IsNullOrWhiteSpace(text), $"{language} {key}");
                Assert.AreEqual(korean.Contains("{0}"), text.Contains("{0}"), $"{language} {key}");
                if (language != AppLanguage.Ko)
                    Assert.IsFalse(Regex.IsMatch(text, "[가-힣]"), $"{language} {key}에 한국어가 남음: {text}");
            }
        }
    }

    [TestMethod]
    public Task RelayFailure_IsShownInTheSelectedLanguageNotInDiagnosticKorean() => StaTest.Run(() =>
    {
        Loc.Instance.SetLanguage(AppLanguage.En);
        try
        {
            var text = RelayText.Format(Status("입력 실패: 도착 대기 중 실제 커서 위치가 변경되어 입력을 중지합니다.") with
            { Code = RelayMessage.InputFailed, Fault = RelayMessage.FaultCursorMoved, ReleaseRetryNeeded = true });
            Assert.AreEqual("Input failed: the pointer moved before the press · the button release must be retried", text);

            var windows = RelayText.Format(Status("x") with { Code = RelayMessage.HookInstallFailed, ErrorCode = 5 });
            StringAssert.EndsWith(windows, "(Win32 5)");
        }
        finally { Loc.Instance.SetLanguage(AppLanguage.Ko); }
        return Task.CompletedTask;
    });

    [TestMethod]
    public void AppReason_IsPassedThroughWithoutTheDiagnosticSuffix()
    {
        Assert.AreEqual("Zoom changed", RelayText.Format(Status("Zoom changed · 해제 재시도 필요") with { Detail = "Zoom changed" }));
        Assert.AreEqual("plain", RelayText.Format(Status("plain")));
    }

    [TestMethod]
    public Task RelayException_IsDescribedInTheSelectedLanguage() => StaTest.Run(() =>
    {
        Loc.Instance.SetLanguage(AppLanguage.En);
        try
        {
            Assert.AreEqual("the input worker is not responding", RelayText.Describe(
                new InvalidOperationException("입력 스레드에 요청을 전달하지 못했습니다.").Tagged(RelayMessage.FaultThreadUnavailable)));
            StringAssert.EndsWith(RelayText.Describe(new Win32Exception(5, "거부").Tagged(RelayMessage.FaultInputRefused)), "(Win32 5)");
            Assert.AreEqual("other", RelayText.Describe(new InvalidOperationException("other")));
        }
        finally { Loc.Instance.SetLanguage(AppLanguage.Ko); }
        return Task.CompletedTask;
    });

    private static RelayStatus Status(string message) => new(false, false, false, false, default, message);
}
