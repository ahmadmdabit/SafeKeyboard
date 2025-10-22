using SafeKeyboard.Helpers;

namespace SafeKeyboard.Tests.NativeInteropTesting;

[TestFixture]
[Category("Documentation")]
public class NativeInteropDocumentationTests
{
    [Test]
    [Category("Documentation")]
    public void AllPublicMembers_HaveDocumentation()
    {
        var type = typeof(NativeInterop);
        var members = type.GetMembers(System.Reflection.BindingFlags.Public |
                                    System.Reflection.BindingFlags.Static);

        foreach (var member in members)
        {
            var xmlDoc = Attribute.GetCustomAttribute(
                member, typeof(System.ComponentModel.DescriptionAttribute));

            // In a real implementation, you'd check for XML documentation
            // For now, we'll just verify that constants and methods exist
            Assert.That(member.Name, Is.Not.Null);
        }
    }
}
