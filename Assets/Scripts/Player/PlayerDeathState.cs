using UnityEngine;

public class PlayerDeathState : PlayerState
{
    public PlayerDeathState(Player player) : base(player)
    {
    }

    public override void Enter()
    {
        base.Enter();
        //animator.SetBoolean("isDead", true);
        rb.linearVelocity = Vector2.zero;
    }

    public override void Update()
    {
    }
    
    public override void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

}
