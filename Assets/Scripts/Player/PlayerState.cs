using UnityEngine;

public abstract class PlayerState
{
    protected Player player;
    protected Rigidbody2D rb;
    protected Animator animator;

    public PlayerState(Player player)
    {
        this.player = player;
        this.rb = player.rb;
        this.animator = player.animator;
    }

    protected bool JumpPressed { get => player.jumpPressed; set => player.jumpPressed = value; }
    protected bool JumpReleased { get => player.jumpReleased; set => player.jumpReleased = value; }
    protected Vector2 InputVector { get => player.inputVector; set => player.inputVector = value; }

    public virtual void Enter() { }
    public virtual void Exit() { }
    public virtual void Update() { }
    public virtual void FixedUpdate() { }   
}
