using UnityEngine;

public class Coin : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D collision)
    {
        if (DialogueManager.Instance != null && DialogueManager.Instance.IsDialogueActive)
            return;

        if (collision.gameObject.tag == "Player")
        {
            Player player = collision.gameObject.GetComponent<Player>();
            player.coins += 1;
            Debug.Log("Coins: " + player.coins);       
            Destroy(gameObject);
        }
    }
}


/*
coinleri toplayarak ilerde çıkacak satın alma fırsatlarıyla güçlenebilir.
boost malzemeleri karaktere geçici hız, güç vs verebilir?
yerçekimini değiştir
checkpointler levellerde mantıklı yerlerde olucak
karakterin ismini başta belirleyelim
npc karakterler sonradan ai ile bağlanıcak
düşman parametreleri ai a bağlanıcak
hikaye için cutscene ler olacak
health bar ve can sistemi olacak
yerden can alabilir
karakter öldüğünde en son checkpointten başlar
save sistemi checkpointlerde oto olcak
ilk level mekanik tanıtımı
sonrasında dda varlığı metinle ifade edilecek
en son hikayeye uygun bir level
girişte ana menü başla-seçenekler-credits-çıkış
lokalizasyon?

*/