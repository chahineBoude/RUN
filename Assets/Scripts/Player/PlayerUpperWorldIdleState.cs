using UnityEngine;

public class PlayerUpperWorldIdleState : PlayerState
{
    public PlayerUpperWorldIdleState(Player player) : base(player) { }

    public override void Enter()
    {
        animator.SetBool("IsIdle", true);
    }
    public override void Update()
    {
        base.Update();
        bool isMovingAway = (InputVector.x > 0.1f && player.faceDirection == -1) || (InputVector.x < -0.1f && player.faceDirection == 1);

        if (!player.isGrounded && player.isTouchingWall && rb.linearVelocity.y < 0 && !isMovingAway)
        {
            player.ChangeState(player.wallSlideState);
            return;
        }
        if (Mathf.Abs(player.inputVector.x) > 0.1f)
        {
            player.ChangeState(player.upperMoveState);
        }
        rb.linearVelocity = new Vector2(0, rb.linearVelocity.y);
    }

    public override void Exit()
    {
        animator.SetBool("IsIdle", false);
    }

}