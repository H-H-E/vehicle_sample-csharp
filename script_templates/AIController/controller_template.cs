// meta-name: AI Controller Logic
// meta-description: Methods that need implementing for AI controllers
// meta-default: true
using Godot;

public partial class _CLASS_ : _BASE_
{
    public virtual Godot.Collections.Dictionary GetObs()
    {
        throw new System.NotImplementedException("get_obs is not implemented.");
    }

    public virtual float GetReward()
    {
        throw new System.NotImplementedException("get_reward is not implemented.");
    }

    public virtual Godot.Collections.Dictionary GetActionSpace()
    {
        throw new System.NotImplementedException("get_action_space is not implemented.");
    }

    public virtual void SetAction(Variant action)
    {
        throw new System.NotImplementedException("set_action is not implemented.");
    }
}
