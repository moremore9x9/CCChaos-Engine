using CCChaos.Engine.Input;
using CCChaos.Engine.PortabilitySample;

namespace CCChaos.Engine.PortabilitySample.Tests;

internal sealed class SampleInputSource : IInputSource<SampleAction>
{
    private readonly HashSet<SampleAction> _held = [];

    public void Set(params SampleAction[] held)
    {
        _held.Clear();
        foreach (SampleAction action in held) _held.Add(action);
    }

    public void Poll()
    {
    }

    public bool IsDown(SampleAction action) => _held.Contains(action);
}

internal sealed class SampleDriver
{
    private static readonly TimeSpan FrameTime = TimeSpan.FromTicks(SampleRules.FixedStepTicks);
    private readonly SampleInputSource _source = new();

    public SampleWorldSession Session { get; }
    public ActionInput<SampleAction> Input { get; }

    public SampleDriver(SampleWorldSession? session = null)
    {
        Session = session ?? SampleFixture.NewSession();
        Input = new ActionInput<SampleAction>(_source);
    }

    public void Update(TimeSpan elapsed, params SampleAction[] held)
    {
        _source.Set(held);
        Input.Update();
        Session.Update(elapsed, Input);
    }

    public void Frame(params SampleAction[] held) => Update(FrameTime, held);

    public void Move(SampleAction direction, int frames)
    {
        for (int frame = 0; frame < frames; frame++) Frame(direction);
    }

    public void Release() => Frame();
}

internal static class SampleFixture
{
    public static string ContentRoot => Path.Combine(AppContext.BaseDirectory, "Content");

    public static SampleWorldSession NewSession(ulong seed = SampleRules.DefaultSeed) => new(ContentRoot, seed);
}
