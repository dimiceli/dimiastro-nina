using System.ComponentModel.Composition;
using System.Windows;

namespace Dimiastro.Nina.Dockables;

[Export(typeof(ResourceDictionary))]
public partial class TargetsDockableTemplates : ResourceDictionary {
    public TargetsDockableTemplates() {
        InitializeComponent();
    }
}
