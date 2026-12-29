using UnityEngine;

public class PlayerWallSlideState : PlayerState
{
    private float wallSlideSpeed = -2f;
    public PlayerWallSlideState(Player player) : base(player) { }

    public override void Enter()
    {
        animator.SetBool("WallGrabbing", true);
        player.rb.gravityScale = 0f;
    }

    public override void Update()
    {
        base.Update();
        if (JumpPressed)
        {
            player.jumpPressed = false;
            player.ChangeState(player.wallJumpState);
            return;   
        } 

        if (!player.isTouchingWall || player.isGrounded ||(InputVector.x > 0.1f && player.faceDirection == -1) || (InputVector.x < -0.1f && player.faceDirection == 1))
            player.ChangeState(player.upperIdleState);
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        rb.linearVelocity = new Vector2(0, wallSlideSpeed * player.GravityDirection);
    }

    public override void Exit()
    {
        animator.SetBool("WallGrabbing", false);
    }

}
