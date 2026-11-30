using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using TitanControl.ViewModels.Page;

namespace TitanControl.Views.Pages
{
    public partial class OptionsPage : BasePage
    {
        public override PageId Id => PageId.Options;
        public override Dock Dock => Dock.Left;

        public OptionsPage()
        {
            InitializeComponent();
        }
    }
}