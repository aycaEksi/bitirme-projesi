using System.Collections.Generic;
using UnityEngine;

namespace Vitaluna
{
    /// <summary>Basit TR/EN metin tablosu. Loc.Lang: 0 = English, 1 = Türkçe.</summary>
    public static class Loc
    {
        public static int Lang;
        static readonly Dictionary<string, string[]> D = new Dictionary<string, string[]>();

        public static string T(string key)
        {
            string[] v;
            if (D.TryGetValue(key, out v)) return v[Lang == 1 ? 1 : 0];
            return key;
        }

        public static string F(string key, params object[] args)
        {
            return string.Format(T(key), args);
        }

        public static void Load()
        {
            Lang = PlayerPrefs.GetInt("vt_lang", Application.systemLanguage == SystemLanguage.Turkish ? 1 : 0);
        }

        public static void Set(int lang)
        {
            Lang = lang;
            PlayerPrefs.SetInt("vt_lang", lang);
            PlayerPrefs.Save();
        }

        static void A(string k, string en, string tr) { D[k] = new[] { en, tr }; }

        static Loc()
        {
            // ---------------------------------------------------------------- UI
            A("title.sub", "a moonlit trial for one very determined woman", "çok kararlı bir kadının ay ışığındaki sınavı");
            A("btn.new", "New Game", "Yeni Oyun");
            A("btn.levels", "Level Select", "Bölüm Seç");
            A("btn.controls", "Controls", "Kontroller");
            A("btn.back", "Back", "Geri");
            A("btn.lang", "Language: English", "Dil: Türkçe");
            A("btn.resume", "Resume", "Devam");
            A("btn.restart", "Restart level", "Bölümü yeniden başlat");
            A("btn.soundon", "Sound: on", "Ses: açık");
            A("btn.soundoff", "Sound: off", "Ses: kapalı");
            A("btn.menu", "Main menu", "Ana menü");
            A("btn.next", "Next", "İleri");
            A("btn.nextlevel", "Next level", "Sonraki bölüm");
            A("btn.continue", "Continue", "Devam et");
            A("btn.begin", "Begin", "Başla");
            A("btn.gotit", "Got it", "Anladım");
            A("btn.close", "Close", "Kapat");
            A("btn.again", "Try again", "Tekrar dene");
            A("btn.playagain", "Play again", "Tekrar oyna");
            A("btn.agree", "I agree", "Kabul ediyorum");
            A("btn.send", "Send", "Gönder");
            A("btn.skip", "Skip", "Geç");
            A("mode.label", "Mode", "Mod");
            A("mode.A", "Mode A", "Mod A");
            A("mode.B", "Mode B", "Mod B");
            A("code.label", "Your code", "Kodunuz");
            A("title.hint", "Pick Mode A or Mode B, then start. Try both when you can!", "Mod A veya Mod B seçip başlayın. Fırsat bulunca ikisini de deneyin!");
            A("hud.hp", "HP", "CAN");
            A("hud.pm", "pM", "pM");
            A("hud.level", "Lv {0}/10", "Böl. {0}/10");
            A("hud.weaponhint", "[Q] switch   [F] attack", "[Q] değiştir   [F] saldır");
            A("hud.muted", "muted", "sessiz");
            A("hud.press_e", "Press E", "E'ye bas");
            A("hud.slowly", "Slowly, dear...", "Yavaş, kızım...");
            A("hud.banner", "LEVEL {0}", "BÖLÜM {0}");
            A("hud.moves", "A / D or Arrows: move   Space: jump   Shift: run   F: attack   Q: switch   E: interact", "A / D ya da Oklar: yürü   Boşluk: zıpla   Shift: koş   F: saldır   Q: silah   E: etkileşim");
            A("hud.stats", "Hidden stats  (Tab)", "Gizli değerler  (Tab)");
            A("stat.morality", "morality", "ahlak");
            A("stat.mercy", "mercy", "merhamet");
            A("stat.exploration", "exploration", "keşif");
            A("stat.aggression", "aggression", "saldırganlık");
            A("stat.greed", "greed", "açgözlülük");
            A("weapon.sword", "SWORD", "KILIÇ");
            A("weapon.arrow", "ARROW", "OK");
            A("weapon.wand", "WAND", "ASA");
            A("pause.title", "Paused", "Duraklatıldı");
            A("dead.title", "Game Over", "Oyun Bitti");
            A("dead.sub", "Your hearts ran out. The level begins again, and so does your ledger.", "Kalpların tükendi. Bölüm baştan başlıyor, defterin de.");
            A("clear.title", "Level {0} complete", "Bölüm {0} tamamlandı");
            A("clear.coins", "Coins", "Altın");
            A("clear.kills", "Kills", "Öldürülen");
            A("clear.spared", "Spared", "Bağışlanan");
            A("clear.letters", "Letters", "Mektup");
            A("end.kills", "Kills / spared", "Öldürme / bağışlama");
            A("end.time", "Time", "Süre");
            A("end.min", "min", "dk");
            A("end.wed", "The Wedding", "Düğün");
            A("end.wedsub", "The Kingdom has a new ruler. The turtle approves.", "Krallığın yeni bir hükümdarı var. Kaplumbağa onaylıyor.");
            A("end.beggar", "A Cup by the Gates", "Kapıdaki Küçük Bir Kâse");
            A("end.knight", "A Knight of the Kingdom", "Krallığın Şövalyesi");
            A("end.queen", "A Kingdom of Your Own", "Kendi Krallığın");
            // ---- Mod B: final özeti yedek metinleri (dil modeli çalışmazsa)
            A("end.wait", "The Prince is writing the last chapter...", "Prens son bölümü yazıyor...");
            A("ep.wed.golden", "You rule beside the Prince for decades. Harvests are plentiful, borders are quiet, and the people sing your name in the squares.", "Yıllarca Prens'in yanında hüküm sürüyorsun. Hasatlar bol, sınırlar sessiz, halk meydanlarda adını söylüyor.");
            A("ep.wed.steady", "The reign is decent and mostly calm. There are quarrels at court and lean winters, but the kingdom holds together.", "Hükümdarlık düzgün ve çoğunlukla sakin geçiyor. Sarayda tartışmalar, kıt kışlar var ama krallık ayakta kalıyor.");
            A("ep.wed.troubled", "You win the Prince's hand, but ruling proves harder than winning. Ministers whisper, and the court never quite trusts you.", "Prens'in elini kazanıyorsun ama yönetmek kazanmaktan zor çıkıyor. Bakanlar fısıldaşıyor, saray sana hiç tam güvenmiyor.");
            A("ep.wed.ruinous", "The wedding is magnificent. The reign is not. Unrest spreads, and one cold winter the crown becomes more burden than honour.", "Düğün muhteşem. Hükümdarlık değil. Huzursuzluk yayılıyor ve soğuk bir kışta taç, onurdan çok yüke dönüşüyor.");
            A("ep.tag.aggressive", "Your quick temper follows you onto the throne.", "Çabuk öfkelenen mizacın seni tahta kadar takip ediyor.");
            A("ep.tag.peaceful", "Your gentleness is remembered long after you.", "Yumuşak huyun, sen gittikten sonra da uzun süre anılıyor.");
            A("ep.tag.greedy", "Your love of gold is never quite satisfied.", "Altına olan sevgin hiçbir zaman tam doymuyor.");
            A("ep.tag.passive", "You wait for things to happen, and mostly, they happen without you.", "Olayların olmasını bekliyorsun ve çoğu şey sensiz oluyor.");
            A("ep.tag.other", "In the end, you are simply yourself.", "Sonunda sadece kendin oluyorsun.");
            A("fate.beggar", "You have fewer than 5 coins. Without them, there is no road home. You settle by the palace gates, holding out a small cup. Every passing suitor stares at you.", "5'ten az altının var. Altın olmadan eve giden yol yok. Saray kapısının yanına yerleşip küçük bir kâse uzatıyorsun. Geçen her talip sana bakıyor.");
            A("fate.knight", "The Prince will not marry you, but he respects a person who finishes what they start. He hands you a sword and a title. You become a Knight of the Kingdom.", "Prens seninle evlenmeyecek ama başladığı işi bitiren birine saygı duyar. Sana bir kılıç ve bir unvan veriyor. Krallığın Şövalyesi oluyorsun.");
            A("fate.queen", "Your purse is heavy enough to buy an army. You found a kingdom of your own, name it, and send a very polite letter to Vitaluna. It begins: \"Dear Prince, I challenge you.\"", "Kesen bir orduyu satın alacak kadar ağır. Kendi krallığını kuruyor, adını koyuyor ve Vitaluna'ya çok kibar bir mektup gönderiyorsun. Şöyle başlıyor: \"Sevgili Prens, sana meydan okuyorum.\"");
            A("controls.title", "Controls", "Kontroller");
            A("controls.r1a", "A / D  or  ← / →", "A / D  ya da  ← / →");
            A("controls.r1b", "Move  (hold Shift to run)", "Yürü  (koşmak için Shift)");
            A("controls.r2a", "Space / W / ↑", "Boşluk / W / ↑");
            A("controls.r2b", "Jump  (hold for a higher jump)", "Zıpla  (basılı tut: daha yüksek)");
            A("controls.r3a", "F / X / J", "F / X / J");
            A("controls.r3b", "Attack with the current weapon", "Seçili silahla saldır");
            A("controls.r4a", "Q", "Q");
            A("controls.r4b", "Switch weapon  (sword / arrow / wand)", "Silah değiştir  (kılıç / ok / asa)");
            A("controls.r5a", "E", "E");
            A("controls.r5b", "Read letters, talk, interact", "Mektup oku, konuş, etkileşim");
            A("controls.r6a", "S / ↓ + Space", "S / ↓ + Boşluk");
            A("controls.r6b", "Drop through a wooden platform", "Tahta platformdan aşağı in");
            A("controls.r7a", "Tab", "Tab");
            A("controls.r7b", "Show the hidden stats", "Gizli değerleri göster");
            A("controls.r8a", "Esc", "Esc");
            A("controls.r8b", "Pause   (M = mute)", "Duraklat   (M = ses kapat)");
            A("controls.tip", "Stomp Spike and Phantom from above. Shoot Dubjac. Cacti cannot be killed.", "Spike ve Hayalet'in üstüne zıpla. Dubjac'ı vur. Kaktüsler öldürülemez.");
            A("dlg.space", "Space", "Boşluk");
            A("dlg.choose", "Press 1 / 2, or arrows + Enter, or click", "1 / 2'ye bas, ya da oklar + Enter, ya da tıkla");
            A("consent.title", "Before you play", "Oynamadan önce");
            A("consent.body",
              "This build is part of a university graduation research project on adaptive difficulty.\n\nWhile you play, anonymous gameplay data is recorded (damage, deaths, time, choices, difficulty ratings) and sent to the researchers' server. No name, e-mail or personal data is collected. You will be asked to try both Mode A and Mode B.\n\nYou can quit at any time. By pressing the button below you agree to this anonymous data collection.",
              "Bu sürüm, uyarlanabilir zorluk üzerine bir üniversite bitirme araştırma projesinin parçasıdır.\n\nOynarken anonim oyun verileri (hasar, ölüm, süre, seçimler, zorluk puanları) kaydedilir ve araştırmacıların sunucusuna gönderilir. İsim, e-posta veya kişisel veri toplanmaz. Hem Mod A'yı hem Mod B'yi denemeniz istenecek.\n\nİstediğiniz an çıkabilirsiniz. Aşağıdaki düğmeye basarak bu anonim veri toplamayı kabul etmiş olursunuz.");
            A("fb.title", "How should the NEXT level feel?", "SONRAKİ bölüm nasıl olsun?");
            A("fb.easy", "Easier", "Daha kolay");
            A("fb.same", "About the same", "Aynı kalsın");
            A("fb.hard", "Harder", "Daha zor");
            A("fb.sub", "Your answer is only used for research.", "Cevabınız sadece araştırma için kullanılır.");
            A("net.offline", "offline - data will be sent later", "çevrimdışı - veriler sonra gönderilecek");
            A("net.ok", "connected", "bağlı");
            A("dbg.title", "DDA debug (F3)", "DDA hata ayıklama (F3)");

            // ---------------------------------------------------------------- level names
            A("lv.0", "The Moonlit Path", "Ay Işıklı Patika");
            A("lv.1", "Whispering Hollow", "Fısıldayan Çukur");
            A("lv.2", "Letters in the Brush", "Çalılardaki Mektuplar");
            A("lv.3", "The Gauntlet", "Çetin Geçit");
            A("lv.4", "The Wizard's Crossing", "Büyücünün Geçidi");
            A("lv.5", "Greater Powers", "Yüce Güçler");
            A("lv.6", "Vita Lake", "Vita Gölü");
            A("lv.7", "A Kind Soul", "İyi Bir Ruh");
            A("lv.8", "Moon Birds", "Ay Kuşları");
            A("lv.9", "The Palace Road", "Saray Yolu");

            // ---------------------------------------------------------------- intro
            A("intro.1", "Welcome to Vitaluna!\nThe Prince of the Kingdom has made quite the announcement: he shall marry the woman who braves every trial, overcomes every obstacle, and reaches him swiftly and successfully!\n\nComplete every level, reach the Prince, and claim your chance to rule the Kingdom! Simple enough.. Surely.",
                         "Vitaluna'ya hoş geldin!\nKrallığın Prensi büyük bir duyuru yaptı: Her sınavı göğüsleyen, her engeli aşan ve ona çabuk ve başarılı biçimde ulaşan kadınla evlenecek!\n\nTüm bölümleri tamamla, Prens'e ulaş ve krallığı yönetme şansını kap! Yeterince basit.. Değil mi?");
            A("intro.2", "Before You Begin - A Few Important Reminders:\n1- Throughout your journey, the Greater Powers will be watching you. Every choice, action, every little misdeed will have its consequence. So choose wisely... or don't. They are watching either way.\n2- You will receive plenty of warnings and information. Do keep in mind that not all of it will be necessary for your own good. Deciding whom, or what, to trust is entirely up to you.\n3- And do try to hurry. You are far from the only warrior seeking the Prince. Should the Prince accept you, you will never have to worry about the coins. But should you arrive too late... You will need 5 coins to go back home.",
                         "Başlamadan Önce - Birkaç Önemli Hatırlatma:\n1- Yolculuğun boyunca Yüce Güçler seni izleyecek. Her seçimin, her eylemin, her küçük kötülüğün bir sonucu olacak. Akıllıca seç... ya da seçme. Onlar yine de izliyor.\n2- Bir sürü uyarı ve bilgi alacaksın. Hepsinin senin iyiliğin için olmadığını unutma. Kime, neye güveneceğine sen karar verirsin.\n3- Ve acele etmeye bak. Prens'i arayan tek savaşçı sen değilsin. Prens seni kabul ederse altın derdin kalmaz. Ama çok geç kalırsan... Eve dönmek için 5 altına ihtiyacın olacak.");

            // ---------------------------------------------------------------- taunts (title, p1, p2)
            T3("sg", "Pointed Ground", "Sivri Zemin",
               "Pointed ground. Ground that is pointed. A true mystery how it might hurt you.", "Sivri zemin. Sivri olan bir zemin. Sana nasıl zarar verebileceği tam bir muamma.",
               "Jump over it. The ground is not going to apologise.", "Üstünden atla. Zemin senden özür dilemeyecek.");
            T3("cactus", "Prickly", "Dikenli",
               "Prickly the Cactus. He stays exactly where he is, and he expects you to do the same.", "Dikenli Kaktüs. Olduğu yerde duruyor ve senin de aynısını yapmanı bekliyor.",
               "Touch him and you'll learn why. Jump over, please. He cannot be killed, so do not try to be clever.", "Dokunursan nedenini öğrenirsin. Lütfen üstünden atla. Öldürülemez, bu yüzden akıllılık yapma.");
            T3("spike", "Spike", "Spike",
               "This one patrols. Back and forth, back and forth, like an overqualified guard.", "Bu devriye geziyor. İleri geri, ileri geri, fazla nitelikli bir muhafız gibi.",
               "Stomp him if you're feeling rude, or hop over him if you're feeling merciful. The Greater Powers are taking notes either way.", "Kabaysan üstüne bas, merhametliysen üstünden atla. Yüce Güçler ikisini de not alıyor.");
            T3("star", "Falling Stars", "Düşen Yıldızlar",
               "Falling stars. Make a wish. Then step away from where it lands, since wishes do not heal.", "Düşen yıldızlar. Bir dilek tut. Sonra düştüğü yerden uzaklaş, çünkü dilekler yara iyileştirmez.",
               "A little mark appears before the star falls. How considerate of the sky.", "Yıldız düşmeden önce küçük bir işaret belirir. Gökyüzü ne kadar nazik.");
            T3("coin", "Coins", "Altınlar",
               "Coins! Shiny, round and entirely optional. They sit on ledges and platforms off the beaten path, so grabbing them costs you some effort. You collect them just by touching them.", "Altınlar! Parlak, yuvarlak ve tamamen isteğe bağlı. Ana yolun dışındaki çıkıntılarda ve platformlarda duruyorlar, yani almak biraz emek ister. Dokunmanız yeterli.",
               "Gather more than five in a level and every extra one tips you toward Greed. Just so you know.", "Bir bölümde beşten fazla toplarsan fazladan her biri seni Açgözlülük'e doğru iter. Bilgin olsun.");
            T3("ghost", "Phantom", "Hayalet",
               "A Phantom. It floats about at head height, looking sad, which is not an excuse.", "Bir Hayalet. Baş hizasında süzülüyor, üzgün görünüyor, ama bu bir mazeret değil.",
               "Shoot it, stab it or jump on it. Or jump over it, if you're the forgiving sort. Press F to attack, Q to switch weapons.", "Vur, bıçakla ya da üstüne zıpla. Ya da affedici biriysen üstünden atla. Saldırmak için F, silah değiştirmek için Q.");
            T3("dubjac", "Dubjac", "Dubjac",
               "Dubjac. Once he spots you, he will not stop following. Ignoring him is a plan with a short future.", "Dubjac. Seni görünce peşini bırakmaz. Onu görmezden gelmek kısa ömürlü bir plan.",
               "He cannot be stomped. Turn around and shoot him with F. Dead things stop following.", "Üstüne basılmaz. Dön ve F ile vur. Ölüler takip etmeyi bırakır.");
            T3("bottle", "Trash", "Çöp",
               "Trash. Pick it up and the world gets a little better. Walk past it and, well, the world notices.", "Çöp. Topla, dünya biraz daha iyi olur. Yanından geç, dünya fark eder.",
               "You pick bottles up by walking into them. They disappear. Magic.", "Şişeleri üstlerinden geçerek toplarsın. Kaybolurlar. Sihir.");
            T3("shade", "The Hooded One", "Kukuletalı",
               "The Hooded One. He does not move, and he dislikes you from a distance. He throws dark orbs about it.", "Kukuletalı. Kıpırdamaz ve seni uzaktan sevmez. Bunun için karanlık küreler fırlatır.",
               "You can shoot his orbs out of the air, jump over him, or simply sulk and walk past. He is not stompable.", "Kürelerini havada vurabilir, üstünden atlayabilir ya da küsüp yürüyüp geçebilirsin. Üstüne basılmaz.");
            T3("letter", "Envelopes", "Zarflar",
               "Envelopes. Little notes about the Prince, left by someone who clearly has too much time.", "Zarflar. Prens hakkında, belli ki fazlasıyla boş vakti olan biri tarafından bırakılmış küçük notlar.",
               "Press E next to one to read it. Totally optional, like most wisdom. Collecting letters warms you up; ignoring them does the opposite.", "Okumak için yanında E'ye bas. Tamamen isteğe bağlı, çoğu bilgelik gibi. Mektup toplamak seni ısıtır; görmezden gelmek tersini yapar.");
            T3("turtle", "Vita Turtle", "Vita Kaplumbağası",
               "Vita Turtles. Slow, gentle, lovely. They are completely harmless.", "Vita Kaplumbağaları. Yavaş, nazik, sevimli. Tamamen zararsızlar.",
               "You can still kill one, if you've decided to be that person. Everyone is watching.", "İstersen yine de öldürebilirsin, öyle biri olmaya karar verdiysen. Herkes izliyor.");
            T3("bird", "Luna Bird", "Luna Kuşu",
               "Luna Birds drift past at head height. Harmless, and pretty about it.", "Luna Kuşları baş hizasında süzülür. Zararsız ve güzeller.",
               "Of course, a clean shot is a clean shot. Do remember who is watching.", "Tabii temiz bir atış temiz bir atıştır. Kimin izlediğini unutma.");

            // ---------------------------------------------------------------- letters
            string[] le = {
                "The Prince rises before the sun, mostly to remind the sun who is in charge.",
                "He once refused a crown because it clashed with his cape. Then he found a matching crown.",
                "The fox at his side has never been named. It has, however, been consulted on matters of state.",
                "Rumour says he admires those who spare the weak. Rumour is occasionally right.",
                "He fears the strong who have forgotten mercy. His own words, written in a very small journal.",
                "Every candidate before you arrived with a sword. He remembers the ones who arrived with manners.",
                "The Prince cannot abide wasted coins. He cannot abide hoarded ones either. Choose a side.",
                "He reads every letter sent to him. It takes him a long time. Do write neatly.",
                "A servant swears he once saw the Prince help a turtle cross the royal road. Slowly.",
                "The Greater Powers keep a ledger on every suitor. Yours is already getting interesting.",
                "He dislikes liars, though he keeps three court jesters. The jesters are, he says, honest liars.",
                "The palace walls are very thick. Nobody yet knows what he keeps inside them.",
                "Do not rush him. Do not keep him waiting. Both have been tried. Both ended badly.",
                "If you are reading this, you are exploring. The Prince likes explorers. Probably.",
                "The Prince's favourite colour is a secret. It is the one on the dress you will not wear.",
                "He once marched a whole army around a sleeping cat. Be like the army." };
            string[] lt = {
                "Prens güneşten önce kalkar, çoğunlukla güneşe patronun kim olduğunu hatırlatmak için.",
                "Bir keresinde pelerinine uymadığı için bir tacı reddetti. Sonra uyan bir taç buldu.",
                "Yanındaki tilkiye hiç isim verilmedi. Ama devlet işlerinde danışılıyor.",
                "Söylentiye göre zayıfları bağışlayanlara hayranmış. Söylenti bazen haklı çıkar.",
                "Merhameti unutan güçlülerden korkarmış. Çok küçük bir günlüğe yazdığı kendi sözleri.",
                "Senden önceki her aday kılıçla geldi. O, nezaketle gelenleri hatırlıyor.",
                "Prens boşa harcanan altına tahammül edemez. Biriktirilene de edemez. Bir taraf seç.",
                "Kendisine gönderilen her mektubu okur. Uzun sürer. Düzgün yaz.",
                "Bir uşak, Prens'in bir kaplumbağanın kraliyet yolunu geçmesine yardım ettiğini gördüğüne yemin ediyor. Yavaşça.",
                "Yüce Güçler her talip için bir defter tutar. Seninki şimdiden ilginçleşiyor.",
                "Yalancılardan hoşlanmaz, ama üç saray soytarısı vardır. Soytarılar, der, dürüst yalancılardır.",
                "Saray duvarları çok kalın. İçinde ne sakladığını henüz kimse bilmiyor.",
                "Onu acele ettirme. Onu bekletme. İkisi de denendi. İkisi de kötü bitti.",
                "Bunu okuyorsan keşfediyorsun demektir. Prens kâşifleri sever. Muhtemelen.",
                "Prens'in en sevdiği renk bir sır. Giymeyeceğin elbisenin rengi.",
                "Bir keresinde tüm bir orduyu uyuyan bir kedinin etrafından dolaştırdı. Ordu gibi ol." };
            for (int i = 0; i < le.Length; i++) A("letter." + i, le[i], lt[i]);

            // ---------------------------------------------------------------- floating labels
            A("fx.slain", "Slain", "Öldürüldü");
            A("fx.statue", "Broke a statue", "Heykel kırıldı");
            A("fx.spared", "Spared", "Bağışlandı");
            A("fx.greedy", "Greedy", "Açgözlü");
            A("fx.tidy", "Tidy", "Düzenli");
            A("fx.ignored", "Ignored", "Görmezden gelindi");
            A("fx.missed", "Missed", "Kaçırıldı");
            A("fx.curious", "Curious", "Meraklı");
            A("fx.stolen", "Stolen!", "Çalındı!");
            A("fx.wise", "Wise!", "Bilge!");
            A("fx.kind", "Kind!", "Nazik!");
            A("fx.cold", "Cold!", "Soğuk!");
            A("fx.borrowed", "Borrowed...", "Ödünç alındı...");
            A("fx.honest", "Honest!", "Dürüst!");

            // ---------------------------------------------------------------- events: names
            A("n.wizard", "Wizard", "Büyücü");
            A("n.angel", "Angel", "Melek");
            A("n.azrail", "Azrail", "Azrail");
            A("n.oldwoman", "Old Woman", "Yaşlı Kadın");
            A("n.road", "The Road", "Yol");
            A("n.prince", "The Prince", "Prens");
            A("n.letter", "Letter", "Mektup");

            // mage
            A("mage.1", "Well, well. A young woman marching toward the Prince with a determined face and very questionable boots.", "Vay vay. Kararlı bir yüz ve çok şüpheli botlarla Prens'e doğru yürüyen genç bir kadın.");
            A("mage.2", "I am the Wizard of this crossing. I can teach you real magic. But real magic takes time. A great deal of time.", "Ben bu geçidin Büyücüsüyüm. Sana gerçek büyüyü öğretebilirim. Ama gerçek büyü zaman alır. Hem de çok.");
            A("mage.3", "...Of course, I did leave my staff leaning against that rock. Over there. Unguarded. I'm sure nobody here is the thieving type.", "...Tabii asamı şu kayaya yaslayıp bıraktım. Şurada. Korumasız. Eminim burada hırsızlık yapacak kimse yoktur.");
            A("mage.learn", "Learn his magic (lose time)", "Büyüsünü öğren (zaman kaybet)");
            A("mage.steal", "Steal his wand", "Asasını çal");
            A("mage.l1", "Wise choice. Sit. Breathe. Do not move. Magic dislikes fidgeting.", "Akıllıca seçim. Otur. Nefes al. Kıpırdama. Büyü kıpırdanmadan hoşlanmaz.");
            A("mage.s1", "Hey! That is my... Oh. You took it. How bold. How very rude. I will miss that staff dearly.", "Hey! O benim... Ah. Aldın. Ne cüretkâr. Ne kaba. O asayı çok özleyeceğim.");
            A("mage.s2", "[New weapon: Wand. You now carry 3 weapons. Press Q to switch. All your attacks hit 3x harder. The Greater Powers saw that, by the way.]", "[Yeni silah: Asa. Artık 3 silah taşıyorsun. Değiştirmek için Q. Tüm saldırıların 3 kat güçlü. Bu arada Yüce Güçler bunu gördü.]");
            A("mage.d1", "There. Your blade and your arrows now carry a little real magic. All your attacks hit 2x harder.", "İşte. Kılıcın ve oklarında artık biraz gerçek büyü var. Tüm saldırıların 2 kat güçlü.");
            A("mage.d2", "Was that dull? Yes. Was it worth it? Time will tell, and so will the Greater Powers.", "Sıkıcı mıydı? Evet. Değdi mi? Zaman gösterecek, Yüce Güçler de.");
            // angel
            A("angel.1", "Little traveler... I bring a warning from the Greater Powers.", "Küçük yolcu... Yüce Güçler'den bir uyarı getirdim.");
            A("angel.2", "In the lands ahead, you will meet the Vita Turtles and the Luna Birds. They are gentle, and they are harmless. Please, do not hurt them.", "İleride Vita Kaplumbağaları ve Luna Kuşları ile karşılaşacaksın. Nazikler ve zararsızlar. Lütfen onlara zarar verme.");
            A("angel.3", "Every life you spare will be remembered. Go gently.", "Bağışladığın her can hatırlanacak. Nazikçe git.");
            A("angel.l1", "The little moon birds again... They only wish to fly overhead in peace.", "Yine küçük ay kuşları... Sadece huzur içinde uçmak istiyorlar.");
            A("angel.l2", "Please, hurt none of them. Every life you spare lights the way.", "Lütfen hiçbirine zarar verme. Bağışladığın her can yolu aydınlatır.");
            A("angel.btn", "I will remember that", "Hatırlayacağım");
            // azrail
            A("az.1", "Psst. Over here. Ignore the scythe, it is purely decorative.", "Psst. Buraya. Tırpanı boşver, tamamen süs.");
            A("az.2", "Ahead lie the Vita Turtles and the Luna Birds. Harmless-looking creatures, I admit. But they drain your power, little by little.", "İleride Vita Kaplumbağaları ve Luna Kuşları var. Zararsız görünüyorlar, kabul. Ama gücünü azar azar emiyorlar.");
            A("az.3", "Kill them. Every. Single. One. I am only trying to help, of course.", "Öldür onları. Hepsini. Teker teker. Tabii ki sadece yardım etmeye çalışıyorum.");
            A("az.l1", "Birds again. Feeding on your power with every moment you stand there. You know what to do.", "Yine kuşlar. Orada durduğun her an gücünle besleniyorlar. Ne yapacağını biliyorsun.");
            A("az.l2", "Shoot them. All of them. I'm only trying to help you.", "Vur onları. Hepsini. Sadece sana yardım etmeye çalışıyorum.");
            A("az.btn", "...Noted", "...Not edildi");
            // nene
            A("nene.1", "Oh, dear... this bag is heavier than it looks, and my knees are lighter than they used to be.", "Ah, kızım... bu çanta göründüğünden ağır, dizlerim de eskisinden hafif.");
            A("nene.2", "Walk with me a little way? Warning, dear: I am SLOW. You will move much slower while I am with you, the monsters will not wait, and the Prince does not like travellers who waste time.", "Benimle biraz yürür müsün? Uyarayım kızım: ben YAVAŞIM. Yanımdayken çok daha yavaş olacaksın, canavarlar beklemez ve Prens zaman kaybeden yolcuları sevmez.");
            A("nene.join", "Join her and lose time", "Ona katıl ve zaman kaybet");
            A("nene.no", "Tell her you are busy", "Meşgul olduğunu söyle");
            A("nene.j1", "Bless you, dear! Come along, then. Slowly, mind. Slowly.", "Allah razı olsun kızım! Hadi gel o zaman. Yavaş ama, yavaş.");
            A("nene.j2", "[She walks with you for the rest of the level. You are MUCH slower and the monsters feel faster. Time lost will count with the Prince.]", "[Bölümün geri kalanında seninle yürüyor. Belirgin şekilde YAVAŞLADIN ve canavarlar daha hızlı hissettiriyor. Kaybedilen zaman Prens'in gözünde sayılır.]");
            A("nene.n1", "Oh. Of course. Everyone is busy these days... Off you go, dear.", "Ah. Tabii. Bugünlerde herkes meşgul... Git bakalım kızım.");
            // dress
            A("dress.1", "Look at yourself! Mud on your coat, mud on your boots, a twig in your hair. You cannot stand in front of a Prince like this.", "Kendine bak! Paltonda çamur, botlarında çamur, saçında bir dal. Prens'in karşısına böyle çıkamazsın.");
            A("dress.2", "Conveniently, a washing line hangs beside the road. Pretty dresses, drying in the moonlight. Nobody around. How very convenient.", "Çok uygun bir şekilde yolun kenarında bir çamaşır ipi var. Ay ışığında kuruyan güzel elbiseler. Etrafta kimse yok. Ne kadar da uygun.");
            A("dress.take", "Grab a pretty dress from the rope!", "İpten güzel bir elbise kap!");
            A("dress.keep", "Keep my clothes", "Kendi kıyafetlerimi koru");
            A("dress.t1", "A fine dress! It fits suspiciously well. Somewhere, a woman is going to have a very confusing morning.", "Güzel bir elbise! Şüpheli derecede iyi oturuyor. Bir yerlerde bir kadının çok kafa karıştırıcı bir sabahı olacak.");
            A("dress.k1", "You keep your muddy coat. It has character. The Prince will either love it or hate it. Probably both.", "Çamurlu paltonu koruyorsun. Karakteri var. Prens ya çok sevecek ya nefret edecek. Muhtemelen ikisi birden.");
            // prince
            A("pr.accept", "Accept Fate", "Kaderi kabul et");
            A("pr.late1", "You made it... I wish you'd made it sooner.", "Başardın... Keşke daha erken başarsaydın.");
            A("pr.late2", "I'm afraid I have already been engaged to another suitor. She arrived while you were still wandering about the woods.", "Korkarım başka bir talibe söz verdim bile. Sen ormanda dolaşırken o geldi.");
            A("pr.late3", "I am sorry. Truly.", "Üzgünüm. Gerçekten.");
            A("pr.n1", "You made it. Through every trial and every obstacle. That is impressive.", "Başardın. Her sınavı ve her engeli aşarak. Etkileyici.");
            A("pr.n2a", "But I have watched how you got here. A kingdom cannot be ruled by someone who leaves so much ruin behind them. I cannot accept you.", "Ama buraya nasıl geldiğini izledim. Arkasında bu kadar yıkım bırakan biri bir krallığı yönetemez. Seni kabul edemem.");
            A("pr.n2b", "But I have watched how you got here, and I am not convinced. Your road was too hard on the ones who could not fight back. I cannot accept you.", "Ama buraya nasıl geldiğini izledim ve ikna olmadım. Yolun, karşılık veremeyenlere çok sert geçti. Seni kabul edemem.");
            A("pr.n3a", "And frankly, the sound of your pockets worries me.", "Ve açıkçası cebindeki sesler beni endişelendiriyor.");
            A("pr.n3b", "I wish it were different.", "Keşke farklı olsaydı.");
            A("pr.think", "The Prince studies you in silence...", "Prens seni sessizce süzüyor...");
            A("pr.wdis", "I will be honest: I am not pleased with the choices you made on the road. I accept you, but I will be watching.", "Dürüst olayım: yolda verdiğin kararlardan memnun değilim. Seni kabul ediyorum ama seni izleyeceğim.");
            A("pr.w1", "You made it. Through every trial, every obstacle. I had almost stopped believing anyone would.", "Başardın. Her sınavı, her engeli aşarak. Birinin başaracağına neredeyse inancımı yitirmiştim.");
            A("pr.w2a", "They tell me you spared the weak along the way. A ruler needs that more than a sword.", "Bana yolda zayıfları bağışladığını söylediler. Bir hükümdarın buna kılıçtan daha çok ihtiyacı var.");
            A("pr.w2b", "You are fierce, I see. Sharp edges, sharp mind. A kingdom needs both a blade and a heart. Work on the heart.", "Sert birisin, görüyorum. Keskin kenarlar, keskin zihin. Bir krallığın hem kılıca hem kalbe ihtiyacı var. Kalbin üzerinde çalış.");
            A("pr.w2c", "You walked a steady road. Neither saint nor tyrant. A good ruler must be a little of both.", "Dengeli bir yol yürüdün. Ne aziz ne tiran. İyi bir hükümdar ikisinden de biraz olmalı.");
            A("pr.w3a", "And that dress is lovely. I won't ask where you found it.", "Ve o elbise çok güzel. Nerede bulduğunu sormayacağım.");
            A("pr.w3b", "And your muddy coat has a certain charm.", "Ve çamurlu paltonun belli bir çekiciliği var.");
            A("pr.w4", "Then it is settled. We shall be married at moonrise.", "O halde mesele kapandı. Ay doğarken evleneceğiz.");
            A("pr.bubble", "...", "...");
        }

        static void T3(string key, string tEn, string tTr, string p1En, string p1Tr, string p2En, string p2Tr)
        {
            A("taunt." + key + ".t", tEn, tTr);
            A("taunt." + key + ".1", p1En, p1Tr);
            A("taunt." + key + ".2", p2En, p2Tr);
        }
    }
}
