using Celeste.Mod.Entities;
using ChroniaHelper.Components;
using ChroniaHelper.Cores;
using ChroniaHelper.Utils.ChroniaSystem;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ChroniaHelper.Entities;

[CustomEntity("ChroniaHelper/FlagSliderIncrementController")]
public class FlagSliderIncrementController : GeneralSetupController
{
    public FlagSliderIncrementController(EntityData data, Vc2 offset) : base(data, offset)
    {
        flag = data.Attr("flag", "flag");
        speed = data.Slider("increment", 1f);
        target = data.Attr("slider", "slider");

        Tag = Tags.TransitionUpdate | Tags.FrozenUpdate;
    }
    private string flag;
    private SelectiveSlider speed;
    private string target;

    private float _sessionValue;

    public override void Added(Scene scene)
    {
        base.Added(scene);

        _sessionValue = target.GetSlider();
    }

    public override void Update()
    {
        base.Update();

        if (flag.GetGeneralInvertedFlag())
        {
            _sessionValue += speed.Value * Engine.DeltaTime;
            target.SetSlider(_sessionValue);
        }
        else
        {
            _sessionValue = target.GetSlider();
        }
    }
}
