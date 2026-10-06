using UnityEngine;

public class PlayerLowerWorldState : PlayerState
{
    public PlayerLowerWorldState(Player player) : base(player) { }

    public override void Enter()
    {
        player.rb.gravityScale = player.flyGravity;
        player.isGrounded = false;
        player.jumpPressed = false;
        player.jumpReleased = false;
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        Vector2 targetVelocity = player.inputVector * player.flySpeed;
        player.rb.linearVelocity = Vector2.MoveTowards(player.rb.linearVelocity, targetVelocity, player.flyAcceleration * Time.fixedDeltaTime);
    }
}