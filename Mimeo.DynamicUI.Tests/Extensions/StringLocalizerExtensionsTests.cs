using AwesomeAssertions;
using Microsoft.Extensions.Localization;
using Mimeo.DynamicUI.Extensions;
using Moq;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;

namespace Mimeo.DynamicUI.Tests.Extensions
{
    public class StringLocalizerExtensionsTests
    {
        [Fact]
        public void GetPropertyName_PrefersStringLocalizerOverDisplayAttribute()
        {
            var model = new SampleViewModel();
            var localizer = CreateLocalizer(new Dictionary<string, string>
            {
                ["sampleviewmodel_withdisplay"] = "Localized Name"
            });

            var field = new FormFieldDefinition(FormFieldType.Text, () => model.WithDisplay);

            localizer.GetPropertyName(field).Should().Be("Localized Name");
            localizer.GetPropertyName(() => model.WithDisplay).Should().Be("Localized Name");
            localizer.GetPropertyName<SampleViewModel>(x => x.WithDisplay).Should().Be("Localized Name");
        }

        [Fact]
        public void GetPropertyName_FallsBackToDisplayAttributeBeforeKey()
        {
            var model = new SampleViewModel();
            var localizer = CreateLocalizer([]);

            var fieldFromExpr = new FormFieldDefinition(FormFieldType.Text, () => model.WithDisplay);
            var fieldFromType = new FormFieldDefinition(typeof(SampleViewModel), typeof(string), nameof(SampleViewModel.WithDisplay));

            localizer.GetPropertyName(fieldFromExpr).Should().Be("Display Name");
            localizer.GetPropertyName(fieldFromType).Should().Be("Display Name");
            localizer.GetPropertyName(() => model.WithDisplay).Should().Be("Display Name");
            localizer.GetPropertyName<SampleViewModel>(x => x.WithDisplay).Should().Be("Display Name");
        }

        [Fact]
        public void GetPropertyName_FallsBackToKeyWhenNeitherLocalizedNorDisplay()
        {
            var model = new SampleViewModel();
            var localizer = CreateLocalizer([]);

            var field = new FormFieldDefinition(FormFieldType.Text, () => model.WithoutDisplay);

            localizer.GetPropertyName(field).Should().Be("sampleviewmodel_withoutdisplay");
            localizer.GetPropertyName(() => model.WithoutDisplay).Should().Be("sampleviewmodel_withoutdisplay");
            localizer.GetPropertyName<SampleViewModel>(x => x.WithoutDisplay).Should().Be("sampleviewmodel_withoutdisplay");
        }

        [Fact]
        public void GetPropertyDescription_PrefersLocalizerThenDisplayThenEmpty()
        {
            var model = new SampleViewModel();
            var localizerWithDesc = CreateLocalizer(new Dictionary<string, string>
            {
                ["sampleviewmodel_withdisplay_desc"] = "Localized Description"
            });
            var emptyLocalizer = CreateLocalizer([]);

            var withDisplayField = new FormFieldDefinition(FormFieldType.Text, () => model.WithDisplay);
            var withoutDisplayField = new FormFieldDefinition(FormFieldType.Text, () => model.WithoutDisplay);

            localizerWithDesc.GetPropertyDescription(withDisplayField).Should().Be("Localized Description");
            emptyLocalizer.GetPropertyDescription(withDisplayField).Should().Be("Display Description");
            emptyLocalizer.GetPropertyDescription(() => model.WithDisplay).Should().Be("Display Description");
            emptyLocalizer.GetPropertyDescription(withoutDisplayField).Should().Be("");
        }

        private static IStringLocalizer CreateLocalizer(Dictionary<string, string> entries)
        {
            var mock = new Mock<IStringLocalizer>();
            mock.Setup(l => l[It.IsAny<string>()])
                .Returns((string key) => entries.TryGetValue(key, out var value)
                    ? new LocalizedString(key, value, resourceNotFound: false)
                    : new LocalizedString(key, key, resourceNotFound: true));
            return mock.Object;
        }

        private class SampleViewModel
        {
            [Display(Name = "Display Name", Description = "Display Description")]
            public string? WithDisplay { get; set; }

            public string? WithoutDisplay { get; set; }
        }
    }
}
