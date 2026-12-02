using System.ComponentModel.Composition;
using System.Windows;

namespace Dimiastro.Nina;

[Export(typeof(ResourceDictionary))]
public partial class Options : ResourceDictionary {
    public Options() {
        InitializeComponent();
    }
}
