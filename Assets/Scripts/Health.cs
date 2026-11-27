using UnityEngine;
using System;

public class Health : MonoBehaviour
{
    public event Action OnDamaged;
    public event Action OnDeath;
    
    public int health;
    public int maxHealth;
    public bool isInvincible = false;
    public bool IsDead {get; private set;}

    private void Awake()
    {
        health = maxHealth;
    }


    public void ChangeHealth(int amount)
    {
        if(IsDead) return;

        if (amount < 0 && isInvincible)
            return;
            
        health += amount;
        
        if (health > maxHealth)
            health = maxHealth;
        
        else if (health <= 0)
            OnDeath?.Invoke();
            
        else if (amount < 0)
            OnDamaged?.Invoke();
    }

    public void ResetHealth()
    {
        IsDead = false;
        isInvincible = false;
        health = maxHealth;
    }
}