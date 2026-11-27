using UnityEngine;

public class PlayerHurtState : PlayerState
{
    public float hurtDuration = 0.5f;
    public float hurtTimer;
    public PlayerHurtState(Player player) : base(player)
    {
    }

    public override void Enter()
    {
        base.Enter();
        hurtTimer = hurtDuration;
        animator.SetBool("IsHurt", true);
    }

    public override void Update()
    {
        base.Update();
        hurtTimer -= Time.deltaTime;
        if (hurtTimer <= 0f)
        {
            player.ChangeState(player.isUpperWorld ? player.upperIdleState : player.lowerWorldState);
        }
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        if (player.isUpperWorld)
            player.ApplyVariableGravity();
    }

    public override void Exit()
    {
        base.Exit();
        animator.SetBool("IsHurt", false);
    }

}
