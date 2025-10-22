using NUnit.Framework;
using SafeKeyboard.Tests.WindowManagerTesting.Helpers;

[SetUpFixture]
public class GlobalWpfContext
{
    private WpfTestContext? wpfContext;

    [OneTimeSetUp]
    public void OneTimeSetUp()
    {
        wpfContext = new WpfTestContext();
        wpfContext.Initialize();
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        wpfContext?.Dispose();
    }
}
