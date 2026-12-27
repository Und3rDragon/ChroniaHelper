using Celeste.Mod.Entities;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils;
using ChroniaHelper.Utils.ChroniaSystem;

namespace ChroniaHelper.Entities;

[CustomEntity("ChroniaHelper/FlagSliderApproachingController")]
public class FlagSliderApproachingController : GeneralSetupController
{
    public FlagSliderApproachingController(EntityData data, Vc2 offset) : base(data, offset)
    {
        targetName = data.Attr("targetName");
        valueWhenOff = data.Slider("valueWhenOff", 0f);
        valueWhenOn = data.Slider("valueWhenOn", 0f);
        timeOrSpeed = data.Float("timeOrSpeed", 1f).ClampMin(0.001f);
        curveMode = (CurveMode)data.Int("curveMode", 0);
        cShape = data.Float("cShape", 1f).ClampMin(0.001f);
        cTime = data.Float("cTime", 1f).ClampMin(0.001f);
    }
    private string targetName;
    private SelectiveSlider valueWhenOff, valueWhenOn;
    private float timeOrSpeed, cShape, cTime;

    private enum CurveMode
    {
        TimeCurve = 0,
        StaticSpeed = 1,
    }
    private CurveMode curveMode;

    public override void ExecuteByUpdateState(bool current, bool previous)
    {
        base.ExecuteByUpdateState(current, previous);

        float target = current ? valueWhenOn.Value : valueWhenOff.Value;
        float m = targetName.GetSlider();

        if (curveMode == CurveMode.StaticSpeed)
        {
            m = Calc.Approach(m, target, timeOrSpeed * Engine.DeltaTime);
        }
        else
        {
            float r0 = 1f - MathF.Pow(1e-4f, Engine.DeltaTime / MathF.Pow(timeOrSpeed, cTime));
            float r = 1f - MathF.Pow(1f - r0, cShape);

            m += (target - m) * r;
        }

        targetName.SetSlider(m);
    }
}
