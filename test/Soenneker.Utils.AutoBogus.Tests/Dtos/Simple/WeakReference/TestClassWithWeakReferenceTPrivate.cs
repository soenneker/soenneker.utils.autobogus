namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple.WeakReference;

public class TestClassWithWeakReferenceTPrivate
{
    private System.WeakReference<TestClassWithSimpleProperties>? WeakReference = null;

    public bool HasReference() => WeakReference != null;
}