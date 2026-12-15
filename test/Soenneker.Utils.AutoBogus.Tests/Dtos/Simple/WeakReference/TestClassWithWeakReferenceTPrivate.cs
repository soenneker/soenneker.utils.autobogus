namespace Soenneker.Utils.AutoBogus.Tests.Dtos.Simple.WeakReference;

public class TestClassWithWeakReferenceTPrivate
{
    private System.WeakReference<TestClassWithSimpleProperties>? WeakReference = null;

    internal bool HasTarget() => WeakReference?.TryGetTarget(out _) == true;
}