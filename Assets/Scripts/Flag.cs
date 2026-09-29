using UnityEngine;

public class Flag : MonoBehaviour
{
    public GameObject winUI;
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (collision.gameObject.tag == "Player")
        {
            Time.timeScale = 0f;
            winUI.SetActive(true);
            //aşağısı restartbutton scriptinde mevcut
            //UnityEngine.SceneManagement.SceneManager.LoadScene("FirstScene");
            //Time.timeScale = 1f;
        }
    } 
}
