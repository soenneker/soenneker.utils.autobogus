using System.ComponentModel;

namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple.Delegates;

public class TestClassWithPropertyChangedEvent
{
    public event PropertyChangedEventHandler? PropertyChanged;

    public void RaisePropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
