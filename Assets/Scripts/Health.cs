using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class Health : MonoBehaviour
{
    [Header("player_health")]
    [Range(1, 5)]
    [SerializeField] private int health = 5;
    [SerializeField] private TextMeshProUGUI HealthText;

    private void Start()
    {
        UpdateHealthUI();
    }

    public void Damage(int damageAmount)
    {
        health -= damageAmount;
        UpdateHealthUI();

        if (health <= 0)
        {
            Debug.Log("lose");
            Die();
        }
    }

    public void UpdateHealthUI()
    {
        if (HealthText != null)
        {
            HealthText.text = "Health: " + health.ToString();
        }
    }

    private void Die()
    {
        int activeSceneIndex = SceneManager.GetActiveScene().buildIndex;
        SceneManager.LoadScene(activeSceneIndex);
    }

    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.CompareTag("Enemy"))
        {
            EnemyDamage enemyDamage = collision.gameObject.GetComponent<EnemyDamage>();
            if (enemyDamage != null)
            {
                Damage(enemyDamage.damage);
            }
        }
    }
}