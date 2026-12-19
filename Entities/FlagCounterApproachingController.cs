using Celeste.Mod.Entities;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;

namespace ChroniaHelper.Entities;

[CustomEntity("ChroniaHelper/FlagCounterApproachingController")]
public class FlagCounterApproachingController : GeneralSetupController
{
    public FlagCounterApproachingController(EntityData data, Vc2 offset) : base(data, offset)
    {
        targetName = data.Attr("targetName");
        valueWhenOff = data.Counter("valueWhenOff", 0);
        valueWhenOn = data.Counter("valueWhenOn", 0);
        timeOrSpeed = data.Float("timeOrSpeed", 1f).ClampMin(0.001f);
        curveMode = (CurveMode)data.Int("curveMode", 0);
        cShape = data.Float("cShape", 1f).ClampMin(0.001f);
        cTime = data.Float("cTime", 1f).ClampMin(0.001f);
    }
    private string targetName;
    private SelectiveCounter valueWhenOff, valueWhenOn;
    private float timeOrSpeed, cShape, cTime;

    private enum CurveMode
    {
        TimeCurve = 0,
        StaticSpeed = 1,
    }
    private CurveMode curveMode;

    private float current;
    private int lastWritten;
    private bool synced;

    public override void ExecuteByUpdateState(bool currentState, bool previous)
    {
        base.ExecuteByUpdateState(currentState, previous);

        int written = targetName.GetCounter();
        if (!synced || written != lastWritten)
        {
            current = written;
            synced = true;
        }

        float target = currentState ? valueWhenOn.Value : valueWhenOff.Value;

        if (curveMode == CurveMode.StaticSpeed)
        {
            current = Calc.Approach(current, target, timeOrSpeed * Engine.DeltaTime);
        }
        else
        {
            float r0 = 1f - MathF.Pow(1e-4f, Engine.DeltaTime / MathF.Pow(timeOrSpeed, cTime));
            float r = 1f - MathF.Pow(1f - r0, cShape);

            current += (target - current) * r;
        }

        lastWritten = (int)MathF.Round(current);
        targetName.SetCounter(lastWritten);
    }
}
