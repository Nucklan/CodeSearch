using Bunit;
using Xunit;
using CodeSearch.Components.Layout;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace CodeSearch.Tests
{
    public class MainLayoutTests : TestContext
    {
        [Fact]
        public void MainLayout_ShouldRenderLogoAndThemeButton_Initially()
        {
            // Arrange
            Services.AddSingleton<ILogger<MainLayout>>(NullLogger<MainLayout>.Instance);

            // Act
            var cut = RenderComponent<MainLayout>();

            // Assert
            Assert.Contains("CodeSearch", cut.Markup);
            Assert.Contains("Theme", cut.Markup);
        }

        [Fact]
        public void MainLayout_ShouldToggleTheme_WhenThemeButtonClicked()
        {
            // Arrange
            Services.AddSingleton<ILogger<MainLayout>>(NullLogger<MainLayout>.Instance);
            var cut = RenderComponent<MainLayout>();

            // Verify initial dark-theme class on the wrapper
            var wrapper = cut.Find(".app-layout");
            Assert.Contains("dark-theme", wrapper.ClassName);
            Assert.DoesNotContain("light-theme", wrapper.ClassName);

            // Find and click the theme toggle button
            var button = cut.Find(".theme-toggle-btn");
            button.Click();

            // Assert: theme class toggled to light-theme
            wrapper = cut.Find(".app-layout");
            Assert.Contains("light-theme", wrapper.ClassName);
            Assert.DoesNotContain("dark-theme", wrapper.ClassName);

            // Act again: Click theme toggle button again
            button.Click();

            // Assert: theme class toggles back to dark-theme
            wrapper = cut.Find(".app-layout");
            Assert.Contains("dark-theme", wrapper.ClassName);
            Assert.DoesNotContain("light-theme", wrapper.ClassName);
        }
    }
}
