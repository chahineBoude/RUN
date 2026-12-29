using UnityEngine;

public class PlayerUpperWorldMoveState : PlayerState
{
    public PlayerUpperWorldMoveState(Player player) : base(player)
    {
    }

    public override void Update()
    {
        base.Update();
        bool isMovingAway = (InputVector.x > 0.1f && player.faceDirection == -1) || (InputVector.x < -0.1f && player.faceDirection == 1);

        if (!player.isGrounded && player.isTouchingWall && rb.linearVelocity.y * player.GravityDirection < 0 && !isMovingAway)
        {
            player.ChangeState(player.wallSlideState);
            return;
        }
        if (Mathf.Abs(player.inputVector.x) < 0.1f)
        {
            player.ChangeState(player.upperIdleState);
        }
    }

    public override void FixedUpdate()
    {
        base.FixedUpdate();
        player.ApplyVariableGravity();
        player.rb.linearVelocity = new Vector2(player.inputVector.x * player.speed, player.rb.linearVelocity.y);
        if (player.jumpPressed && player.isGrounded)
        {
            animator.SetBool("IsJumping", true);
            player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x, player.jumpForce * player.GravityDirection);
            player.jumpPressed = false;
        }
        else if (player.jumpReleased && player.rb.linearVelocity.y * player.GravityDirection > 0)
        {
            animator.SetBool("IsJumping", false);
            player.rb.linearVelocity = new Vector2(player.rb.linearVelocity.x, player.rb.linearVelocity.y * player.fallMultiplier);
            player.jumpReleased = false;
        }
    }

}
