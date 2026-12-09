# Sunum notları (5 dakikalık konuşma)

Durum (9 Aralık 2026): slaytlar baştan yapılacak. Şu anki 6 slaytlık deste yalnızca referans:
https://claude.ai/artifact/UUovriE2X3d6z59sVic4R7

## 1. Giriş: problem

### Benim taslağım

> Players want to interact with the world in games. They want to be able to interact with the world in the games they play. When a plane crashes into a building or a bomb is dropped on it, they want that building to react realistically. But realistic building collapse isn't very feasible in games because it requires both calculating the joints and simulating the particles that will result from the collision. This places a significant computational burden on computers.
>
> Of course, there are ways to achieve this while reducing the computational load. In my research, I examined this situation by simulating an earthquake to collapse buildings and modeled an experiment using the methods I discovered.

### Geri bildirim

- İlk iki cümle aynı şeyi söylüyor; biri gitmeli.
- "particles" yanlış: projede parçacık yok. Her parça bir rigidbody, her bağlantı kırılabilir bir joint, yığında parçalar birbirine temas ediyor. Parçacık enkaz gelecek iş.
- "significant computational burden" belirsiz. Asıl nokta: maliyet tam çöküş anında, oyuncu bakarken patlıyor. Sunumun geri kalanı (ölüm sarmalı) buna dayanıyor.
- "methods I discovered" fazla iddialı: yöntemler oyunlardan ve motor dokümanlarından; biz ölçtük.
- Araştırma sorusu metinde yok.
- ~110 kelime, ~45 s; giriş için ~30 s hedef.

### Önerilen metin (~75 kelime, ~30 s)

> Players want the world to react. When a plane hits a building or a bomb falls on it, they expect the building to come down. In a physics engine that means every fragment becomes a rigid body and every connection a breakable joint, and the cost spikes exactly when the building collapses, the moment the player is watching. So I asked: how far can Unity's built-in physics go, where does it break, why, and what does fixing it cost? I measured that with buildings collapsing in a simulated earthquake.

Karar: bu kısım şimdilik böyle kalıyor.

## 2. Deney tasarımı

### Benim taslağım

> To design the experiment, I created four types of buildings: 3-story, 5-story, 7-story, and 10-story. Each story has 4 columns, 4 beams, 4 walls, and 1 floor slab. These elements are connected to each other by joints. The failure force of each joint is as follows {you add this}.
>
> An earthquake is simulating the collapse of the buildings. The earthquake lasts {duration} seconds and has a magnitude of {force}.
>
> As a baseline, I designed {numberOfScenes} scenes and measured the FPS values by running experiments in those scenes.

### Boşlukların değerleri (rapor, Bölüm 2)

- Joint kırılma kuvvetleri: kolon–kolon 1 000 N; kiriş ve döşeme 300–600 N; duvar 90–120 N. Her bina zemine 4 kolon joint'iyle bağlı.
- Deprem: kinematik zemin x ekseninde sinüs dalgasıyla sallanıyor; genlik 0.5 m, frekans 3 Hz, süre 15 s. Bir koşu: 2 s ayakta, 15 s sarsıntı, 10 s sonrası.
- Sahneler: 5 yük sahnesi, 4 / 20 / 40 / 80 / 120 bina (her tipten 1 / 5 / 10 / 20 / 30). 120 binada 9 750 rigidbody, 23 520 joint.

### Geri bildirim

- "magnitude" kullanma: Richter büyüklüğü çağrıştırıyor. Bizim depremimiz sentetik bir sallantı; genlik ve frekansla anlatılmalı.
- "An earthquake is simulating the collapse" ters kurulmuş: deprem çöküşü simüle etmiyor, çöküşe sebep oluyor.
- "Baseline" ne demek, söylenmeli: optimizasyon yok, projenin varsayılan fizik ayarları.
- Yalnız FPS ölçülmedi: CPU/GPU süresi, fizik süresi, kare başına fizik adımı, uyanık gövde, sağlam joint, bellek de ölçüldü. Sunumun geri kalanı "kare başına adım" sayısına dayanıyor.
- Tekrar ve otomasyon eksik: her sahne 5 kez, otomatik, karışık sırada; medyan alındı.
- Joint kuvvetlerinin neden böyle seçildiğini bir cümleyle söyle: zayıf duvarlar önce, kolonlar en son kırılıyor.

### Önerilen metin (~120 kelime, ~50 s)

> I built four building types: 3, 5, 7 and 10 stories. Each story is pre-split into 4 columns, 4 beams, 4 walls and a floor slab, 13 rigid bodies held together by breakable joints. Column joints break at 1,000 newtons, beams and slabs at 300 to 600, walls at 90 to 120, so a building loses its walls first, then its floors, then falls. The ground shakes sideways for 15 seconds, half a metre at 3 hertz, identically in every run. I made five scenes with 4, 20, 40, 80 and 120 buildings; at 120 that is almost 10,000 bodies and 23,500 joints. The baseline uses Unity's default physics settings. Every scene runs five times automatically, and I log frame time, CPU and GPU time, physics time and physics steps per frame.

Ek (Profiler, karar 9 Aralık): son cümle şu iki cümleyle değişecek. Profiler'ın gösterdiği sonuç burada değil, "sebep" slaytında Profiler Timeline görüntüsüyle anlatılacak.

> Every scene runs five times automatically. In every frame I log frame time, CPU and GPU time, physics time and physics steps per frame through Unity's Profiler API, and a separate profiling pass records about 50 physics markers per frame to show where the time goes.

### Son metin (onaylandı, ~135 kelime, ~55 s)

> I built four building types: 3, 5, 7 and 10 stories. Each story is pre-split into 4 columns, 4 beams, 4 walls and a floor slab, 13 rigid bodies held together by breakable joints. Column joints break at 1,000 newtons, beams and slabs at 300 to 600, walls at 90 to 120, so a building loses its walls first, then its floors, then falls. The ground shakes sideways for 15 seconds, half a metre at 3 hertz, identically in every run. I made five scenes with 4, 20, 40, 80 and 120 buildings; at 120 that is almost 10,000 bodies and 23,500 joints. The baseline uses Unity's default physics settings. Every scene runs five times automatically. In every frame I log frame time, CPU and GPU time, physics time and physics steps per frame through Unity's Profiler API, and a separate profiling pass records about 50 physics markers per frame to show where the time goes.

### Referans: Baseline ayarları (slaytta tablo olarak)

Kaynak: `ProjectSettings/TimeManager.asset`, `ProjectSettings/DynamicsManager.asset`, parça prefabları, `GroundShaker`.

| Ayar | Baseline | Taramada denenen |
|---|---|---|
| Fixed timestep | 0.02 s | 0.01 / 0.03 s |
| Maximum Allowed Timestep | 0.333 s | 0.1 s |
| Solver iterations (position / velocity) | 6 / 1 | 2 / 12 (position) |
| Sleep threshold | 0.005 | 0.05 |
| Joint break force | ×1 (1 000 / 300–600 / 90–120 N) | ×0.5 / ×2 |
| Shake amplitude | 0.5 m (3 Hz, 15 s) | 0.25 / 1.0 m |
| Solver type | PGS (projected Gauss–Seidel) | sabit |
| Broadphase | Sweep and prune | sabit |
| Collision detection | Discrete | sabit |
| Default contact offset | 0.01 m | sabit |
| Gravity | −9.81 m/s² | sabit |
| Display | 1920×1080 pencere, VSync kapalı | sabit |


## 3. Sonuçlar

### Slayt A: ne oldu (onaylandı, ~70 kelime, ~30 s)

> From 4 to 80 buildings, frame rate falls smoothly, from 680 to 68 FPS during the shake. Between 80 and 120 it drops to 3.8, a factor of 18. The key number is physics steps per frame: normally less than one step runs per frame, at 120 buildings every frame runs eleven. CPU frame time reaches 247 milliseconds while the GPU stays under 7, so this is purely a CPU physics problem.

Slaytta tablo olacak (Baseline, sarsıntı evresi, 5 koşunun medyanı; kaynak: Report_Draft.md, Bölüm 5.1):

| Buildings | 4 | 20 | 40 | 80 | 120 |
|---|---|---|---|---|---|
| FPS | 680 | 449 | 296 | 68 | **3.8** |
| Physics steps per frame | 0.1 | 0.1 | 0.2 | 0.7 | **11.1** |
| CPU frame time (ms) | 1.5 | 2.2 | 3.4 | 14.6 | **247** |
| GPU frame time (ms) | 0.5 | 0.6 | 0.7 | 2.9 | 6.3 |

120 sütunu vurgulanacak. Tablonun yanına ya da altına FPS–bina grafiği (`Analysis/out/fps_vs_load_shake.png`) konabilir.

### Slayt B: neden (onaylandı, ~120 kelime, ~50 s)

> Why does it break? Unity advances physics in fixed steps of 20 milliseconds. If a frame takes longer, the next frame runs extra steps to catch up. The Profiler shows what one step really costs: it grows linearly, about 0.2 milliseconds per building, 15.8 milliseconds at 80 buildings and 23.4 at 120. At 80, a step still fits inside the 20 milliseconds it simulates, so the loop keeps up. At 120 it does not: every catch-up step makes the frame longer, which demands even more steps, until the Maximum Allowed Timestep stops it. Here is one such frame in the Profiler: 400 milliseconds, 17 physics steps back to back. This is known as the spiral of death. About 80 percent of each step is PhysX itself, mostly contact generation and the joint solver; the rest is copying positions back to the objects.

Slaytta:

1. Tablo (Baseline, sarsıntı, profil geçişi; kaynak: Report_Draft.md, Bölüm 5.2):

   | Buildings | 4 | 20 | 40 | 80 | 120 |
   |---|---|---|---|---|---|
   | Real time of one 20 ms step (ms) | 0.8 | 3.0 | 7.5 | 15.8 | **23.4** |
   | Fits in 20 ms? | yes | yes | yes | yes | **no** |

2. Profiler Timeline görüntüsü: `Docs/figures/profiler_timeline_load120_baseline.jpg` (tek kare 400 ms, art arda 17 fizik adımı).
3. Küçük kaynak satırı: Unity Manual, “Fixed timestep”; G. Fiedler, “Fix Your Timestep!” (2004).

Hoca sorarsa: görüntüdeki 17 adım profil kaydı sırasında alındı ve kaydın kendisi yük ekliyor. Normal koşularda kare başına ~11 adım çalışıyor.

Süre buraya kadar: giriş 30 s + deney 55 s + Slayt A 30 s + Slayt B 50 s = 2:45. Optimizasyon ve kapanış için ~2:15 kalıyor.

Bölümler arası geçiş cümlesi (optimizasyon kısmına):

> Since the bottleneck is CPU physics, every fix I tested reduces physics work on the CPU: fewer steps per frame, or fewer bodies to simulate.

Not: bu geçiş cümlesi aşağıdaki Slayt C metninin ilk cümlesi oldu; ayrıca söylenmeyecek.

## 4. Optimizasyonlar

### Slayt C: dört optimizasyon (onaylandı, ~95 kelime, ~40 s)

> Since the bottleneck is CPU physics, every fix I tested reduces physics work on the CPU. I implemented four, each as a separate component that the experiment switches on per run, and each aimed at one phase. First, cheaper physics settings: a 30-millisecond step, a lower step cap, fewer solver iterations and an earlier sleep. Second, wake on demand: buildings sleep until the earthquake starts. Third, debris freeze: after the shake, pieces that stay still for one second become kinematic and leave the simulation. Fourth, a budget governor: when a frame exceeds 33 milliseconds, it limits the physics steps per frame. Finally, all four together.

Slaytta tablo (kaynak: Report_Draft.md, Bölüm 3.2):

| Optimization | What it does | Phase |
|---|---|---|
| Settings | Step 0.02 → 0.03 s, step cap 0.333 → 0.1 s, solver iterations 6 → 4, sleep threshold 0.005 → 0.05 | all |
| Wake on demand | All buildings asleep at load, woken when the shake starts | intact |
| Debris freeze | After the shake, a piece below 0.1 m/s for 1 s becomes kinematic | after |
| Budget governor | Frame time over a 33 ms budget: 3 levels, from 2 solver iterations down to 1 step per frame | shake |
| All | The four together | all |

Altında küçük satır: *Considered, left as future work: joint sparsification, particle debris, chunk merging.*

Hoca sorarsa:

- Settings dört ayarı birden değiştiriyor, hangisi işe yarıyor? Parametre taraması ayrı ayrı ölçtü: kazancın çoğu 0.03 s adımdan ve 0.1 s tavandan geliyor.
- Debris freeze neden yalnız sarsıntıdan sonra? Sallanan zeminde hiçbir parça hareketsiz değil; sarsıntıda dondurulan enkaz havada asılı kalırdı.

Süre buraya kadar: 2:45 + 40 s = 3:25. Optimizasyon sonuçları ve kapanış için ~1:35 kalıyor.

### Slayt D: Settings ve Baseline (onaylandı, ~65 kelime, ~25 s)

> First, cheaper settings. At 120 buildings the shake goes from 3.8 to 22 FPS, because physics steps per frame fall from eleven to one and a half: the spiral stops. Intact and after-shake frame rates also rise, to 113 and 41. The parameter sweep shows where the gain comes from: mostly the 30-millisecond step and the lower step cap. The price: the buildings collapse less.

Slayt düzeni (karar 9 Aralık; her optimizasyon slaytı aynı): solda bütün ölçülen değerlerin tablosu, sağda ya da altta FPS çizgi grafiği. İkisi de Baseline ile karşılaştırma.

- Tablo: 120 bina, her evre için Baseline → çözüm, 5 koşunun medyanı. Kaynak: `Analysis/out/presentation/tables.md`.
- Grafik: FPS ve bina sayısı, üç panel (ayakta / sarsıntı / sonrası), gri kesikli çizgi Baseline, turuncu çizgi çözüm, hata çubukları en yavaş–en hızlı koşu. Kaynak: `Analysis/out/presentation/fps_<Koşul>.png`.
- Üretim: `uv run --with pandas --with matplotlib Analysis/presentation_charts.py Analysis/out Analysis/out/presentation`

Settings için grafikten okunan: sarmal yokken (4–80 bina) kazanç küçük; 120 binada sarsıntı 6 kat. Bu yüzden metne isteğe bağlı cümle (~5 s): *At low loads the gain is small, because there is no spiral to stop.*

Süre uyarısı: beş optimizasyon slaytı × ~20 s = ~1:40. Kapanışla birlikte 5 dakikayı ~30–60 s aşıyor. Kısaltma seçenekleri: WakeOnDemand ve DebrisFreezer'ı tek slaytta anlatmak, ya da All'u kapanışla birleştirmek.

### Slayt E: WakeOnDemand ve Baseline (~65 kelime, ~25 s)

> Second, wake on demand: every building sleeps until the earthquake starts. At rest, awake bodies drop from almost 10,000 to zero, and frame rate triples, from 68 to 218. During the shake it does not help; it is even slightly slower, because sleeping buildings lose no joints at rest, so the shake starts with 23,500 joints instead of 19,300.

İsteğe bağlı açıklama cümlesi (~5 s): *PhysX only simulates awake bodies; a sleeping body costs no contacts, no solver work and no integration.*

Slaytta: `Analysis/out/presentation/fps_WakeOnDemand.png` ve tablo (aşağıda "Optimizasyon tabloları > WakeOnDemand"). Vurgulanacak satırlar: ayakta FPS 68.3 → 218, ayakta Physics.Simulate 6.4 → 0.3 ms, ayakta uyanık gövde 9 657 → 0, sarsıntı başında joint 19 282 → 23 520.

Grafikten okunan: fark yalnız ayakta panelinde; sarsıntı ve sonrası panellerinde çizgiler üst üste.

Neden uyanık gövde FPS'i düşürüyor (hoca sorarsa):

- PhysX her adımda (saniyede 50 kez) yalnız uyanık gövdeleri simüle ediyor. Uyanık gövde her adımda temas araması (broadphase, narrowphase), kısıt çözücü (joint'ler ve temaslar, 6 iterasyon), entegrasyon ve pozun Transform'a geri yazılması demek.
- Uyuyan gövde (enerjisi `sleepThreshold` altında) bu işlerin hiçbirine girmiyor. Joint'le bağlı gövdeler bir ada oluşturuyor; birlikte uyuyup birlikte uyanıyorlar.
- Ölçüm (120 bina, ayakta): uyanık gövde 9 657 → 0, Physics.Simulate 6.4 → 0.3 ms/kare, CPU 14.7 → 4.6 ms, FPS 68 → 218.
- Baseline'da binalar kendiliğinden uyumuyor: iteratif çözücü 10 katlı joint zincirini tam çözemiyor, kalan titreşim enerjiyi 0.005 eşiğinin üstünde tutuyor. Tarama bunu destekliyor: eşik 0.05 ile uyanık gövde 9 700 → 8 200 (ayakta 77 FPS); 12 iterasyonla 6 400 (ayakta 112 FPS).

Uygulamada çıkan sorun (hoca sorarsa):

- İlk deneme çalışmadı: yeni yüklenen kinematik zemin ilk 2 fizik adımında uyanık sayılıyor ve joint'le bağlı bütün binaları uyandırıyordu.
- `SleepProbe` ile ölçüldü: `Load_020`'nin 1 625 gövdesi `Sleep()` sonrası uyuyor, bir adım sonra hepsi uyanık.
- Düzeltme: bileşen, zemin uyuyana kadar `Sleep()`'i tekrarlıyor.
- Yan bulgu: binalar uyurken dururken hiç joint kırılmıyor (23 520 / 23 520). Baseline'daki ~%18 kayıp ayakta duran binaları simüle etmekten geliyor.

Süre buraya kadar: 3:25 + Settings 25 s + WakeOnDemand 25 s = 4:15. Kalan 45 s'ye DebrisFreezer, BudgetGovernor, All ve kapanış sığmıyor; kısaltma kararı bu üçünden sonra verilecek.

### Slayt F: DebrisFreezer ve Baseline (~75 kelime, ~28 s)

> Third, debris freeze. After the shake, the fallen pieces never fall asleep on their own: almost 9,700 bodies stay awake. So every 0.2 seconds I check each piece. A piece that stays below 0.1 metres per second for one second becomes kinematic and leaves the simulation. Awake bodies drop to under 600, and after-shake frame rate goes from 9.5 to 158, a factor of 17. Intact and shake are unchanged, because it only starts after the shake.

Slaytta: `Analysis/out/presentation/fps_DebrisFreezer.png` ve tablo (aşağıda "Optimizasyon tabloları > DebrisFreezer"). Vurgulanacak satırlar (sarsıntı sonrası):

| Metrik | Baseline | DebrisFreezer |
|---|---|---|
| FPS | 9.5 | 158 |
| Physics.Simulate (ms/kare) | 75.0 | 1.7 |
| Adım/kare | 5.38 | 0.32 |
| Uyanık gövde | 9 697 | 584 |

Grafikten okunan: fark yalnız "sonrası" panelinde; ayakta ve sarsıntı panellerinde çizgiler üst üste.

Hoca sorarsa:

- Neden sarsıntı sırasında dondurmuyoruz? Zemin hareket ederken üstündeki hiçbir şey durgun değil. Sarsıntıda dondurulan parça zemin oynarken havada asılı kalırdı. Phase I'deki "uzaktaki enkazı dondur" planı bu yüzden bırakıldı.
- Bedeli: sonda kalan sağlam joint 1 505 → 1 023, yani daha çok yıkılma. Olası sebep: donan parçalar hareket etmeyen destekler oluyor, hâlâ hareket eden enkaz kalan joint'leri daha çok kırıyor. Doğrudan ölçülmedi.
- Neden sıfıra inmiyor? `Physics.PublishResultsStage` adım başına hâlâ 2.4 ms. Donmuş kinematik gövdeler de poz geri yazılırken dolaşılıyor.
- GPU 7.4 → 1.2 ms: açıklanmadı, kazanç olarak sunma.
- All içinde daha zayıf: 6 341 gövde uyanık kalıyor (tek başına freezer: 584). 4 solver iterasyonu ve 0.03 s adımla yığınlar 0.1 m/s sınırının üstünde daha uzun titriyor.

Süre buraya kadar: 4:15 + 28 s = 4:43. BudgetGovernor, All ve kapanış için 17 s kalıyor; kısaltma kararı gerekli.

### Slayt G: BudgetGovernor ve Baseline (~85 kelime, ~32 s)

> Fourth, a budget governor. It watches the frame time against a 33-millisecond budget, which is 30 FPS. When frames are too slow, it goes up three levels: fewer solver iterations, then at most two physics steps per frame, then one. During the shake, steps per frame fall from eleven to one, and frame rate goes from 3.8 to 32, with the steadiest frame time of all. The price is slow motion: the 15-second shake takes 21.5 seconds.

Slaytta: `Analysis/out/presentation/fps_BudgetGovernor.png` ve tablo (aşağıda "Optimizasyon tabloları > BudgetGovernor"). Vurgulanacak satırlar (sarsıntı):

| Metrik | Baseline | BudgetGovernor |
|---|---|---|
| FPS | 3.8 | 32.3 |
| p95 kare süresi (ms) | 422 | 32.6 |
| Physics.Simulate (ms/kare) | 203 | 21.7 |
| Adım/kare | 11.12 | 1.08 |
| Uyanık gövde | 9 728 | 9 750 |

Grafikten okunan: en büyük fark sarsıntı panelinde; sonrası da 9.5 → 38. Ayakta governor daha yavaş (68'e karşı 49).

Hoca sorarsa:

- Ne değişiyor? Bir adımın maliyeti değil, adım sayısı. Uyanık gövde aynı (9 750). Spiral of death'i kare başına adım sayısını sınırlayarak kesiyor.
- Neden yavaş çekim? Adım sınırlıyken her karede gerçek zamandan az oyun zamanı simüle ediliyor. Fiedler'in önerdiği tercih: spiral yerine yavaş çekim. Sarsıntının gerçek süresi: Baseline 16.9 s, Maximum Allowed Timestep 0.1 ile 17.8 s, governor ile 21.5 s.
- Ayakta FPS neden 68 → 49? Sahne yüklenirken ~550 ms'lik tek kare governor'ı 2. seviyeye itiyor. İnme eşiği bütçenin %60'ı, yani 20 ms. Ayakta bir adım ~15 ms sürdüğü için kare eşiğin yakınında kalıyor; governor 1–2. seviyede takılıyor. Çözüm: yükleme takılmalarını yok saymak ya da eşikler arasını açmak.
- Yıkım değişiyor mu? Evet: sonda 1 505 yerine 2 912 joint sağlam, yani daha az yıkım. Daha az iterasyon ve daha uzun etkin adım joint'leri yumuşatıyor; daha azı kırılma kuvvetine ulaşıyor.
- Geri inme kuralı: kare bütçenin %60'ının altında 0.5 s kalmalı.

Süre buraya kadar: 4:43 + 32 s = 5:15. All ve kapanış yok; kısaltma şart. Öneri: All'ı kapanışla tek cümlede birleştir; Slayt B ve tasarımı 10'ar s kısalt.

### Slayt H: All ve Baseline (~70 kelime, ~26 s)

> Finally, all four together. This is the only condition that is good in every phase: 230 FPS at rest, 30 during the shake and 50 after it, against 68, 3.8 and 9.5 for the baseline. But the parts interact: the freezer works less well, because with fewer solver iterations the debris keeps moving, and the buildings collapse less, with 2,700 joints left instead of 1,500.

Slaytta: `Analysis/out/presentation/fps_All.png` ve tablo (aşağıda "Optimizasyon tabloları > All"). Vurgulanacak satırlar:

| Metrik | Baseline | All |
|---|---|---|
| FPS (ayakta / sarsıntı / sonrası) | 68 / 3.8 / 9.5 | 230 / 30.1 / 49.5 |
| Adım/kare (sarsıntı) | 11.12 | 0.99 |
| Uyanık gövde (ayakta) | 9 657 | 0 |
| Uyanık gövde (sonrası) | 9 697 | 6 341 |
| Sonda sağlam joint | 1 505 | 2 741 |

Grafikten okunan: üç panelde de All, Baseline'ın üstünde; bunu sağlayan tek koşul.

Hoca sorarsa:

- All'daki Settings değerleri: 0.03 s adım, 0.1 s Maximum Allowed Timestep, 4 solver iterasyonu. Üstüne WakeOnDemand, DebrisFreezer ve governor.
- Sarsıntıda neden governor'ın tek başına aldığı sonuçtan (32.3 FPS) biraz düşük? Sarsıntı 23 520 sağlam joint ile başlıyor. Daha çok yapı ayakta, narrowphase touches ~iki katı; bir adım 23.4 yerine 30.9 ms. Yine de kazanıyor: kare başına 11 adım yerine 1.
- Freezer neden zayıf? Sarsıntıdan sonra 6 341 gövde uyanık (tek başına freezer: 584). 4 iterasyon, daha uzun adım ve daha çok sağlam joint yüzünden yığınlar 0.1 m/s sınırının üstünde daha uzun hareket ediyor.
- Yavaş çekim? Var, governor'dan az: sarsıntı 15 s yerine 17.4 s (governor tek başına 21.5 s).
- p95 neden governor'dan kötü (49'a karşı 33 ms)? Ağır adımlar yüzünden kare süresi daha az sabit.
- Düşük yük: 20 binada All, Baseline'dan yavaş (~373'e karşı ~450 FPS). Olası sebep governor ek yükü, açıklanmadı; sunumda söyleme.

Süre buraya kadar: 5:15 + 26 s = 5:41. Kapanış yok; kısaltma şart.

### Optimizasyon tabloları (120 bina, Baseline → çözüm)

#### Settings

| 120 buildings | Intact | Shake | After |
|---|---|---|---|
| FPS | 68.3 → 113 | 3.8 → 22.4 | 9.5 → 40.7 |
| Frame time (ms) | 14.6 → 8.9 | 264 → 44.7 | 106 → 24.6 |
| 95th percentile frame time (ms) | 18.5 → 20.0 | 422 → 89.2 | 277 → 29.3 |
| CPU frame time (ms) | 14.7 → 9.0 | 247 → 44.2 | 115 → 24.8 |
| GPU frame time (ms) | 3.4 → 1.4 | 6.3 → 4.6 | 7.4 → 4.7 |
| Physics.Simulate (ms per frame) | 6.4 → 3.2 | 203 → 33.0 | 75.0 → 15.5 |
| Physics steps per frame | 0.73 → 0.30 | 11.12 → 1.48 | 5.38 → 0.82 |
| Awake bodies | 9 657 → 9 750 | 9 728 → 9 750 | 9 697 → 9 710 |
| Total Used Memory (MB) | 667 → 674 | 659 → 669 | 658 → 667 |
| Intact joints (shake start / end) | | 19 282 → 18 975 | 1 505 → 3 439 |

#### WakeOnDemand

| 120 buildings | Intact | Shake | After |
|---|---|---|---|
| FPS | 68.3 → 218 | 3.8 → 3.5 | 9.5 → 10.8 |
| Frame time (ms) | 14.6 → 4.6 | 264 → 290 | 106 → 92.9 |
| 95th percentile frame time (ms) | 18.5 → 6.9 | 422 → 420 | 277 → 262 |
| CPU frame time (ms) | 14.7 → 4.6 | 247 → 271 | 115 → 101 |
| GPU frame time (ms) | 3.4 → 1.2 | 6.3 → 4.9 | 7.4 → 7.1 |
| Physics.Simulate (ms per frame) | 6.4 → 0.3 | 203 → 223 | 75.0 → 65.6 |
| Physics steps per frame | 0.73 → 0.23 | 11.12 → 12.37 | 5.38 → 4.71 |
| Awake bodies | 9 657 → 0 | 9 728 → 9 100 | 9 697 → 9 688 |
| Total Used Memory (MB) | 667 → 676 | 659 → 666 | 658 → 666 |
| Intact joints (shake start / end) | | 19 282 → 23 520 | 1 505 → 1 431 |

#### DebrisFreezer

| 120 buildings | Intact | Shake | After |
|---|---|---|---|
| FPS | 68.3 → 66.1 | 3.8 → 3.7 | 9.5 → 158 |
| Frame time (ms) | 14.6 → 15.1 | 264 → 267 | 106 → 6.3 |
| 95th percentile frame time (ms) | 18.5 → 19.0 | 422 → 420 | 277 → 9.4 |
| CPU frame time (ms) | 14.7 → 15.5 | 247 → 250 | 115 → 7.0 |
| GPU frame time (ms) | 3.4 → 3.6 | 6.3 → 6.4 | 7.4 → 1.2 |
| Physics.Simulate (ms per frame) | 6.4 → 6.7 | 203 → 205 | 75.0 → 1.7 |
| Physics steps per frame | 0.73 → 0.76 | 11.12 → 11.38 | 5.38 → 0.32 |
| Awake bodies | 9 657 → 9 685 | 9 728 → 9 732 | 9 697 → 584 |
| Total Used Memory (MB) | 667 → 675 | 659 → 668 | 658 → 667 |
| Intact joints (shake start / end) | | 19 282 → 19 302 | 1 505 → 1 023 |

#### BudgetGovernor

| 120 buildings | Intact | Shake | After |
|---|---|---|---|
| FPS | 68.3 → 49.1 | 3.8 → 32.3 | 9.5 → 38.1 |
| Frame time (ms) | 14.6 → 20.4 | 264 → 31.0 | 106 → 26.3 |
| 95th percentile frame time (ms) | 18.5 → 35.5 | 422 → 32.6 | 277 → 27.9 |
| CPU frame time (ms) | 14.7 → 20.5 | 247 → 31.0 | 115 → 26.3 |
| GPU frame time (ms) | 3.4 → 4.2 | 6.3 → 4.3 | 7.4 → 4.3 |
| Physics.Simulate (ms per frame) | 6.4 → 10.8 | 203 → 21.7 | 75.0 → 17.6 |
| Physics steps per frame | 0.73 → 1.03 | 11.12 → 1.08 | 5.38 → 1.00 |
| Awake bodies | 9 657 → 9 750 | 9 728 → 9 750 | 9 697 → 9 706 |
| Total Used Memory (MB) | 667 → 673 | 659 → 668 | 658 → 668 |
| Intact joints (shake start / end) | | 19 282 → 18 771 | 1 505 → 2 912 |

#### All

| 120 buildings | Intact | Shake | After |
|---|---|---|---|
| FPS | 68.3 → 230 | 3.8 → 30.1 | 9.5 → 49.5 |
| Frame time (ms) | 14.6 → 4.3 | 264 → 33.2 | 106 → 20.2 |
| 95th percentile frame time (ms) | 18.5 → 6.6 | 422 → 48.9 | 277 → 32.9 |
| CPU frame time (ms) | 14.7 → 4.4 | 247 → 33.0 | 115 → 20.3 |
| GPU frame time (ms) | 3.4 → 1.4 | 6.3 → 3.6 | 7.4 → 4.1 |
| Physics.Simulate (ms per frame) | 6.4 → 0.2 | 203 → 24.4 | 75.0 → 11.9 |
| Physics steps per frame | 0.73 → 0.14 | 11.12 → 0.99 | 5.38 → 0.66 |
| Awake bodies | 9 657 → 0 | 9 728 → 9 612 | 9 697 → 6 341 |
| Total Used Memory (MB) | 667 → 671 | 659 → 663 | 658 → 663 |
| Intact joints (shake start / end) | | 19 282 → 23 520 | 1 505 → 2 741 |

## 5. Kapanış (~70 kelime, ~26 s)

Girişteki dört soruya sırayla cevap: ne kadar ileri gidebiliyor, nerede kırılıyor, neden, düzeltmenin bedeli ne.

> So, to answer the question. Unity's built-in physics handles about 80 of these buildings. It breaks when one physics step costs more than the 20 milliseconds it simulates; then the engine falls into a spiral of death. Each optimization fixes one phase, and together they keep 120 buildings near 30 FPS. But the fix has a price: the buildings collapse less, or the collapse runs in slow motion. Frame rate is bought with fidelity. Thank you.

Slaytta: dört kısa satır, her biri bir soruya cevap.

- 80 bina: 68 FPS
- Bir adım 20 ms'yi aşınca spiral başlıyor (120 binada 23.4 ms)
- All: 230 / 30 / 50 FPS
- Bedel: daha az yıkım, yavaş çekim

Hoca sorarsa: bellek ve GPU sınırlayıcı değil. Bir adımın ~%80'i PhysX simülasyonu, ~%20'si pozların Transform'a geri yazılması.

## 6. Süre ve kısaltma önerisi

Toplam: 5:41 + 26 s = 6:07. 5 dakika için ~67 s kesmek gerekiyor. Öneri (karar verilmedi):

| Bölüm | Şimdi | Hedef | Ne çıkar |
|---|---|---|---|
| Deney tasarımı | 55 s | 40 s | bina elemanlarının sayımı |
| Slayt B (sebep) | 50 s | 35 s | ayrıntılar |
| Slayt C (liste) | 40 s | 20 s | yalnız adlar; her optimizasyonun kendi slaytı var |
| Slayt D (Settings) | 25 s | 18 s | tarama cümlesi |
| Slayt G (BudgetGovernor) | 32 s | 25 s | üç seviyenin listesi |
| Slayt H (All) | 26 s | 21 s | "parts interact" cümlesi kısalır |

Bu kesintilerle toplam ~4:58.
