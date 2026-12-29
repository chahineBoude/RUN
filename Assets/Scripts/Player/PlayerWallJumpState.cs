using UnityEngine;

public class PlayerWallJumpState : PlayerState
{
    private float wallJumpTimer;
    private int wallJumpDirection;
    public PlayerWallJumpState(Player player) : base(player) { }

    public override void Enter()
    {
        base.Enter();
        animator.SetBool("IsJumping", true);
        player.jumpPressed = false;
        player.jumpReleased = false;
        wallJumpDirection = -player.faceDirection;
        wallJumpTimer = player.wallJumpDuration;
        player.rb.linearVelocity = new Vector2(wallJumpDirection * player.wallJumpForce.x, player.wallJumpForce.y * player.GravityDirection);
    }

    public override void Update()
    {
        base.Update();
        player.jumpReleased = false;
        wallJumpTimer -= Time.deltaTime;
        if (wallJumpTimer <= 0)
        {
            player.ChangeState(player.upperMoveState);
        }
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        player.ApplyVariableGravity();
        player.rb.linearVelocity = new Vector2(player.wallJumpForce.x * wallJumpDirection, player.rb.linearVelocity.y);
    }

    public override void Exit()
    {
        animator.SetBool("IsJumping", false);
        player.jumpReleased = false;
    }

}
