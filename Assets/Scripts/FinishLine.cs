using UnityEngine;
using UnityEngine.SceneManagement;

public class FinishLine : MonoBehaviour
{
    [Header("end game setup")]
    [SerializeField] private GameObject winPanel;   
    [SerializeField] private AudioClip winSound; //"masa" if you have audio clip for winning
    private bool hasWon = false;

    private void Start()
    {
        if (winPanel != null)
            winPanel.SetActive(false);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!hasWon && other.CompareTag("Player"))
        {
            hasWon = true;

            if (winPanel != null)
                winPanel.SetActive(true);

            if (winSound != null)
                AudioSource.PlayClipAtPoint(winSound, transform.position);

            Time.timeScale = 0f; 
        }
    }

    public void RestartLevel()
    {
        Time.timeScale = 1f; 
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}