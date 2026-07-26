using UnityEngine;

public class Flag : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player")
        {
            //Time.timeScale = 0f;
            UnityEngine.SceneManagement.SceneManager.LoadScene("FirstScene");
            //Time.timeScale = 1f;
        }
    } 
}
