# GAME DESIGN DOCUMENT (GDD) — TIRTA BORNEO

## Header Proyek & Batasan Produksi
- **Judul Utama (Sementara):** Tirta Borneo
- **Alternatif Judul:** Bara Kalimantan / Rimba Padam: Operasi ADXL
- **Tema Utama:** Penanggulangan Kebakaran Hutan & Lahan (Karhutla) Kalimantan
- **Mode Permainan:** Single-Player **Endless Runner** (Skor Tertinggi & Jarak Tempuh Terjauh)
- **Format Visual:** **2D Pseudo-3D Perspective Runner** (`1920x1080`, `60 FPS`) — kamera berada di belakang punggung pemain menghadap cakrawala hutan, menggunakan 100% aset sprite 2D yang membesar secara perspektif dari titik hilang (*vanishing point*).
- **Engine & Konfigurasi Proyek:** `Unity 6 (6000.6.8f1)` — **2D URP** (`Assets/Settings/UniversalRP.asset`, `Assets/Settings/Renderer2D.asset`), New Input System (`Assets/Settings/InputSystem_Actions.inputactions`), dan `com.unity.pipeline` (`1.0.1`) untuk integrasi Unity CLI.
- **Perangkat Kontrol Utama:** Sensor Kemiringan Arduino **ADXL** via Serial Port (`COM17`, `115200` baud, data CSV `X,Y,Z`) dengan dukungan penuh **Keyboard Fallback** untuk pengujian dan aksesibilitas.

---

## 1. High Concept & Overview

### High Concept
Gim *endless runner* 2D bergaya *pseudo-3D* (ala *Subway Surfers* dalam wujud ilustrasi 2D) yang dikendalikan langsung menggunakan gerak kemiringan tangan melalui sensor akselerometer Arduino ADXL. Pemain berperan sebagai **Raka**, petugas pemadam kebakaran hutan (Manggala Agni) yang terus berlari menerobos koridor hutan Kalimantan yang dilanda kebakaran sembari membawa senapan air bertekanan tinggi yang **menembak otomatis (*auto-shoot*)**. Pemain harus menyeimbangkan insting menghindar (*miring kiri/kanan, angkat untuk lompat, tunduk untuk meluncur*) dengan strategi ***Push-Your-Luck***: bertahan sejenak di jalur yang membara agar semprotan air sempat memadamkan pohon/semak demi poin dan kombo besar sebelum menabrak.

### Setting & Atmosfer
Berlatar di jalan setapak tanah gambut di tengah hutan tropis Kalimantan (pohon ulin, meranti, dan pakis hutan) yang diselimuti langit senja jingga berasap dan hujan abu. Di kejauhan tampak siluet hutan berkabut asap dan lidah api di cakrawala, sementara jalur di depan pemain memperlihatkan kontras tajam antara warna api merah-jingga dengan semprotan air biru sian cerah milik pemain.

### Genre & Pilar Desain
- **Genre:** 2D Pseudo-3D Endless Runner, Auto-Shooter, Motion-Controlled Arcade.
- **Pilar 1 — Kontrol Fisik Alami & Responsif:** Setiap gerakan tangan (miring kiri/kanan, angkat atas, tunduk bawah) dipetakan 1:1 dengan arah pandang mata dari belakang karakter, dilengkapi kalibrasi titik nol dan *deadzone* anti-guncang.
- **Pilar 2 — *Push-Your-Luck* Auto-Shoot:** Tembakan air otomatis bukan sekadar hiasan; pemain didorong menahan posisi di depan pohon terbakar selama sepersekian detik untuk memadamkan apinya, lalu refleks banting jalur di detik terakhir.
- **Pilar 3 — Keterbacaan Siluet Tinggi:** Empat jenis rintangan memiliki ketinggian, warna, dan posisi jalur yang kontras sehingga dapat dibaca dan direspons dalam kurang dari `0,5` detik.

### Win & Lose Condition
- **Tujuan Utama (Endless):** Bertahan sejauh mungkin, memadamkan sebanyak mungkin titik api untuk menjaga pengali kombo (`x1` hingga `x5`), dan memecahkan rekor **Skor Tertinggi (*High Score*)** serta **Jarak Tempuh (meter)**.
- **Lose Condition:** Pemain memiliki **`3 HP`**. Menabrak rintangan mengurangi `1 HP` disertai *invulnerability frames* (`1,5` detik). Permainan berakhir (**Game Over**) ketika HP menyentuh `0`.

---

## 2. Premis & Identitas Visual

### Premis Singkat
Musim kemarau panjang memicu titik api besar di koridor lahan gambut Kalimantan. Sebagai anggota tim reaksi cepat pemadam hutan, Raka diterjunkan seorang diri menerobos jalur api terdepan dengan prototipe **Senapan Air Tekanan Otomatis (Tirta-X)** untuk membuka jalur evakuasi satwa dan memadamkan titik api sebanyak mungkin sebelum api meluas ke hutan inti.

---

## 3. Gameplay, Mekanika & Sistem Kontrol

### Core Gameplay Loop
1. **Lari & Auto-Shoot:** Karakter terus berlari maju di salah satu dari `3` jalur (`Kiri`, `Tengah`, `Kanan`) sambil menembakkan semburan air otomatis lurus ke depan jalur aktif.
2. **Padamkan vs Hindar (*Push-Your-Luck*):**
   - Jika di depan ada **Semak Api**, bertahan ~`0,45` detik akan memadamkannya total sehingga jalur langsung aman dilewati.
   - Jika di depan ada **Pohon Besar Membara**, bertahan ~`0,7` detik akan memadamkan api tajuknya (bonus poin besar + kombo), **lalu pemain tetap wajib miring Kiri/Kanan** untuk menghindari batang padatnya.
3. **Aksi Vertikal:** Angkat sensor ke atas untuk **melompati** batang pohon rendah berbara, atau tundukkan ke bawah untuk **meluncur (*slide*)** di bawah dahan tinggi yang terbakar dan kepulan asap pekat.
4. **Pemulihan & Overdrive:** Ambil **Tabung Air / Embun Hutan** di jalur aman untuk memulihkan `+1 HP`, atau memicu mode **Hydro Overdrive (`2x` daya padam selama `5,0` detik)** jika HP sudah penuh.

### Metrik Fisika & Proyeksi 2D Pseudo-3D
Kamera menggunakan **2D Orthographic (`1920x1080`, `64 PPU`, `30 x 16,875` unit)** dengan titik tengah horizontal di `X = 0` (`X = -15..+15`, `Y = 0..16,875`).

| Parameter Sistem | Nilai Metrik | Keterangan |
| :--- | :--- | :--- |
| **Titik Hilang (*Horizon*)** | `(0.0, 11.2)` | Pusat perspektif cakrawala tempat objek mulai muncul |
| **Garis Pijakan Pemain (`z = 0`)** | `Y = 2.2` | Posisi vertikal kaki pemain di bagian bawah layar |
| **Lebar Antar-Jalur (`z = 0`)** | `5.0` Unit | Jalur Kiri `-5.0`, Tengah `0.0`, Kanan `+5.0` |
| **Panjang Fokus (*Focal Length*)** | `15.0` Unit | Mengatur kurva pembesaran skala perspektif `p = 15 / (15 + z)` |
| **Jarak Spawn / Despawn** | `z = 100.0` / `z = -12.0` | Objek muncul di horizon (`z=100`) dan masuk pool lagi di `z=-12` |
| **Durasi Pindah Jalur** | `0.16` Detik | Interpolasi halus antar-jalur + *input buffer* `0.15` detik |
| **Lompat (*Jump*)** | Tinggi `3.6` Unit / `0.65` Detik | Kurva parabola; bisa dibatalkan cepat (*Fast-Fall*) dengan *Slide* |
| **Meluncur (*Slide*)** | Durasi `0.70` Detik | Memperkecil tinggi hitbox; bisa dibatalkan instan dengan *Jump* |
| **Tembakan Air (*Auto-Shoot*)** | `10` peluru/detik | `14` damage/peluru, jangkauan `45.0` unit Z, laju `95.0` unit Z/detik |
| **Kesehatan Pemain (`HP`)** | `3 HP` (`1.5s` i-frames) | Ditampilkan sebagai 3 ikon tetes air; layar bergetar saat tertabrak |

### Rumus Proyeksi & Kolisi Deterministik
Untuk setiap objek pada koordinat logis `(lanePos, heightOffset, zDepth)`:
- **Faktor Perspektif:** $p(z) = \frac{15}{15 + z}$
- **Posisi Layar 2D:**
  - $X_{layar} = (\text{lanePos} \times 5.0) \times p(z)$
  - $Y_{layar} = 11.2 - (11.2 - 2.2) \times p(z) + (\text{heightOffset} \times p(z))$
- **Skala Sprite:** $\text{Scale} = \text{BaseScale} \times p(z)$
- **Urutan Render (*Sorting Order*):** $\text{sortingOrder} = \text{round}(1000 - z \times 10)$
- **Kolisi Logis (Bukan `Collider2D`):** Tabrakan dihitung murni dari selisih `zDepth` (`<= 1.6` unit) dan kesamaan jalur (`|deltaLane| <= 0.45`), lalu divalidasi terhadap status vertikal pemain (`Jumping` / `Sliding`).

### Skema Kontrol Sensor ADXL & Keyboard Fallback

Sensor Arduino mengirim data CSV `accelX,accelY,accelZ` melalui `COM17` (`115200` baud). Pembacaan serial ditangani oleh `Assets/2. Script/Input/ArduinoADXLReader.cs` pada **background thread** agar *frame rate* Unity tidak terganggu oleh *timeout* serial, lalu diperhalus menggunakan *Exponential Moving Average* (`alpha = 0,25`) dan dikurangi nilai **Kalibrasi Titik Nol (`CalibrateZero`)**. Untuk **Keyboard Fallback**, proyek menggunakan New Input System (`Assets/Settings/InputSystem_Actions.inputactions` / `UnityEngine.InputSystem`).

| Aksi Gameplay | Gerak Sensor ADXL (Sudut Relatif) | Ambang *Reset* (*Deadzone*) | Tombol Keyboard Fallback |
| :--- | :--- | :--- | :--- |
| **Pindah Jalur Kiri** | **Roll Kiri** (`deltaRoll <= -22°`) | Kembali ke `>= -10°` | `A` atau `Panah Kiri` |
| **Pindah Jalur Kanan** | **Roll Kanan** (`deltaRoll >= +22°`) | Kembali ke `<= +10°` | `D` atau `Panah Kanan` |
| **Lompat (*Jump*)** | **Pitch Atas** (`deltaPitch >= +20°`) | Kembali ke `<= +8°` | `W`, `Panah Atas`, atau `Space` |
| **Meluncur (*Slide*)** | **Pitch Bawah** (`deltaPitch <= -20°`) | Kembali ke `>= -8°` | `S` atau `Panah Bawah` |
| **Kalibrasi Titik Nol** | Tahan posisi nyaman di awal sesi | — | `C` (atau tombol UI Kalibrasi) |
| **Jeda (*Pause*)** | — | — | `Esc` atau `P` |

- **Anti Double-Trigger:** Mekanisme *hysteresis* mewajibkan sudut sensor kembali melewati ambang *reset* (disertai jeda minimal `0,22` detik per sumbu) sebelum perintah yang sama dapat terpicu ulang, sehingga pemain bisa berpindah tepat 1 jalur dengan akurat tanpa kebablasan dari jalur kiri langsung ke kanan.

---

## 4. Minimal UI / HUD & Umpan Balik Kontrol

Antarmuka dibuat ringkas agar pandangan ke cakrawala 3 jalur selalu terbuka lebar (`CanvasScaler` `1920x1080`, `Scale With Screen Size`):
- **Pojok Kiri Atas:**
  - **3 Ikon HP (Tetes Air Biru):** Berubah menjadi abu-abu pecah saat berkurang; berkedip merah saat tersisa `1 HP`.
  - **Status Koneksi Sensor:** Lencana kecil menampilkan `ADXL: COM17` (hijau) jika terhubung, atau `KEYBOARD MODE` (kuning) jika port serial tidak aktif, disertai petunjuk singkat `[C] Kalibrasi`.
- **Pojok Kanan Atas:**
  - **Jarak Tempuh (`0000 m`), Skor Total, dan Lencana Kombo (`x1` – `x5`)** yang membesar sebentar (*punch scale*) setiap kali pohon/semak berhasil dipadamkan.
- **Tengah Bawah (Transparan / Halus):**
  - **Indikator Kemiringan (*Tilt Reticle*):** Lingkaran bidik kecil yang menampilkan titik posisi *Pitch/Roll* tangan secara *real-time* terhadap batas ambang pemicu (`±20°/±22°`). Sangat membantu pemain memahami seberapa miring sensor harus digerakkan.
- **Layar Menu & Game Over:**
  - **Main Menu:** Judul gim, tombol **Mulai**, tombol **Kalibrasi Sensor**, pemilihan/tampilan Port COM, dan skor tertinggi lokal (`PlayerPrefs`).
  - **Game Over Panel:** Menampilkan Total Jarak, Jumlah Titik Api Dipadamkan, Skor Akhir, status Rekor Baru, serta tombol **Main Lagi** & **Menu Utama**.

---

## 5. Rintangan, Pola Spawner & Kurva Kesulitan (Endless)

### Tabel 4 Arketipe Rintangan & Item

| Nama Objek | Tipe Jalur | Fire HP | Aksi Pemain & Efek Gameplay | Imbalan Skor |
| :--- | :--- | :--- | :--- | :--- |
| **Pohon Besar Membara (`BurningTrunk`)** | Penuh (1 Jalur) | `100` (~`0,7s` tembak) | Tahan sebentar untuk padamkan api tajuknya, **lalu tetap wajib menghindar ke kiri/kanan** karena batang pohon tetap padat. | `+300` Poin + Naik Kombo |
| **Semak Api (`BurningBush`)** | Penuh (1 Jalur) | `60` (~`0,45s` tembak) | Jika dipadamkan sebelum tertabrak, kobaran lenyap dan **jalur aman diterobos lurus**. Jika gagal padam, wajib pindah jalur. | `+150` Poin + Naik Kombo |
| **Batang Rendah Berbara (`LowLog`)** | Bawah | `40` (Opsional) | **Wajib Lompat (*Pitch Up*)** melewati batang kayu. Tembakan air memadamkan percikan bara untuk poin tambahan. | `+75` Poin (bila bara padam) |
| **Dahan Tinggi & Asap (`HighBranch`)** | Atas | — | Dahan melintang terbakar & gumpalan asap pekat; **Wajib Meluncur (*Pitch Down*)** lewat bawahnya. | `+50` Poin (Lolos bersih) |
| **Tabung Air / Embun (`WaterPickup`)** | Item Aman | — | Dipungut dengan melewatinya: pulihkan **`+1 HP`**. Jika HP sudah penuh (`3/3`), aktifkan **Hydro Overdrive (`2x` damage air selama `5,0s`)**. | `+200` Poin (saat HP penuh) |

### Aturan Keadilan Spawner (*Guaranteed Solvable Path*)
- **Larangan Jalan Buntu:** Sistem *pattern spawner* tidak pernah memunculkan `3` `BurningTrunk` sejajar pada kedalaman Z yang sama; minimal selalu tersedia `1` jalur lolos (baik jalur kosong, `BurningBush` yang sempat dipadamkan, atau `LowLog`/`HighBranch` yang bisa dilewati vertikal).
- **Jarak Aman Dinamis:** Jarak minimal antar-baris rintangan dihitung dinamis berdasarkan kecepatan lari: `minZGap = currentRunSpeed * 0.62f` agar pemain tetap memiliki cukup waktu merespons dengan kemiringan tangan.

### Kurva Kesulitan Endless (`DifficultyManager`)

| Fase Jarak | Kecepatan Lari (Z-unit/dtk) | Kepadatan & Pola Rintangan |
| :--- | :--- | :--- |
| **Zona 1: Pinggir Hutan (`0 – 400 m`)** | `28.0 – 34.0` | 1 rintangan per baris; memperkenalkan `BurningBush`, `LowLog`, `HighBranch`, dan `BurningTrunk` secara bergantian. |
| **Zona 2: Lahan Gambut (`400 – 1.200 m`)** | `34.0 – 48.0` | 2 rintangan per baris; kombinasi `BurningTrunk` di tengah + `LowLog`/`HighBranch` di jalur samping; ritme *Push-Your-Luck* makin intens. |
| **Zona 3: Inti Karhutla (`1.200 m+`)** | `48.0 – 62.0` (Maks) | Pola 2–3 rintangan padat yang menuntut rangkaian *padamkan → geser → lompat/slide* beruntun; *pickup* `WaterPickup` muncul berkala di jalur berisiko. |

- **Sistem Skor & Kombo:** Jarak memberikan `+10` poin per `10` meter; setiap pemadaman berturut-turut meningkatkan pengali kombo (`x1` → `x2` → `x3` → `x4` → `x5`). Pengali kombo kembali ke `x1` jika pemain tertabrak rintangan atau melewati `3` rintangan api tanpa memadamkan satu pun.

---

## 6. Art Direction & Daftar Aset Artist

### Gaya Visual & Hierarki Warna
- **Gaya Gambar:** 2D Stylized Cartoon / Semi-Vector HD dengan garis luar (*outline*) tegas agar siluet tetap jelas meskipun skala sprite mengecil di dekat cakrawala.
- **Kontras Warna:**
  - **Latar & Tanah Gambut:** Cokelat tua arang, jingga senja berasap, dan ungu gelap (saturasi rendah `30–40%`).
  - **Bahaya & Api:** Merah terang, oranye menyala, kuning inti api (saturasi `95%`).
  - **Pemain & Air:** Seragam pemadam kuning-merah reflektif dengan semburan air **biru sian cerah (`#00E5FF`)** dan uap putih agar langsung menonjol di tengah asap.

### Daftar Aset Minimal (MVP) & Penempatan Folder
1. **Karakter Pemain — Raka (Tampak Belakang 3/4) (`Assets/3. Arts/`):**
   - `Run` (`4` frame, membawa selang/senapan air di sisi kanan badan).
   - `LeanLeft` & `LeanRight` (`1` frame masing-masing saat pindah jalur).
   - `Jump` (`2` frame: naik & turun) + sprite `Shadow` oval terpisah di tanah.
   - `Slide` (`1` frame meluncur rendah menyamping).
   - `Hurt` (`1` frame tersentak).
2. **Rintangan & Item (`256 x 256 px` atau proporsional, Pivot: Bottom-Center) (`Assets/3. Arts/`):**
   - `BurningTrunk`: `1` sprite batang pohon ulin + `2–3` frame animasi kobaran api terpisah (dimatikan saat padam) + `1` overlay batang padam beruap.
   - `BurningBush`: `3` frame semak berapi + `1` efek kepulan uap putih saat lenyap.
   - `LowLog`: `1` sprite batang kayu tumbang rendah + `2` frame bara kecil.
   - `HighBranch`: `1` sprite gerbang/dahan kayu melintang tinggi + kabut asap atas (ruang bawah terlihat jelas terbuka).
   - `WaterPickup`: `1` sprite tabung/orb air biru bercahaya.
3. **Efek & Lingkungan (`Assets/3. Arts/`):**
   - `WaterProjectile` (`1` sprite tetes/pancaran air) + partikel percikan uap putih & abu beterbangan.
   - `Track_Ground` (tekstur jalur tanah 3 lajur dengan garis bantu perspektif atau segmen berulang untuk ilusi kecepatan).
   - `Horizon_Sky` (`1` latar langit senja berasap) & `SideTree_Prop` (`2` variasi pohon tepi kiri/kanan yang meluncur di luar jalur untuk mempertegas rasa kecepatan).
4. **Aset UI (`Assets/4. UI/`):**
   - `spr_hp_drop_full`, `spr_hp_drop_empty`, `spr_tilt_ring`, `spr_tilt_dot`, dan panel tombol minimalis.
5. **Aset Audio (`Assets/5. Audio/`):**
   - SFX (semprotan air, kobaran api, uap padam, lompat/slide, tabrakan, pickup air) dan BGM latar hutan.

### Pemetaan Struktur Folder Proyek Unity

| Lokasi | Isi Saat Ini | Rencana Isi / Kegunaan |
| :--- | :--- | :--- |
| Root (`GDD.md`, `AGENTS.md`) | `GDD.md`, `AGENTS.md` | Dokumen desain & panduan teknis di luar `Assets/` |
| `Assets/1. Scenes/` | `SampleScene.unity` | Scene utama gim, menu, dan pengujian |
| `Assets/2. Script/` | `Input/ArduinoADXLReader.cs` | Subfolder domain: `Input/`, `Track/`, `Player/`, `Obstacles/`, `Managers/`, `UI/` |
| `Assets/3. Arts/` | *(Kosong)* | Sprite karakter, rintangan, item, VFX, dan latar/jalur 2D |
| `Assets/4. UI/` | *(Kosong)* | Sprite UI, prefab HUD, overlay Game Over, dan Main Menu |
| `Assets/5. Audio/` | *(Kosong)* | Efek suara (SFX), musik latar (BGM), dan Audio Mixer |
| `Assets/Settings/` | `UniversalRP.asset`, `Renderer2D.asset`, `InputSystem_Actions.inputactions`, dll. | Konfigurasi URP 2D dan New Input System |
| `Assets/Welcome/` | `Welcome2DScript.cs`, `Unity.2D.Welcome.asmdef`, dll. | Aset bawaan template Unity 2D URP |

---

## 7. Rencana Implementasi Bertahap (Milestone)

1. **Milestone 1 — Fondasi Proyeksi & Input:** `Api Compatibility Level` (`.NET Framework` / `NET_4_6`) dan `Assets/2. Script/Input/ArduinoADXLReader.cs` (background thread + EMA + kalibrasi) sudah aktif; lanjutkan dengan implementasi `PlayerInputRouter` (New Input System fallback), `Pseudo3DProjection`, dan `RunnerController` (3 jalur + Jump + Slide) pada `Assets/1. Scenes/SampleScene.unity` (atau scene gameplay di `Assets/1. Scenes/`).
2. **Milestone 2 — Auto-Shoot & 4 Rintangan:** Implementasi `ObjectPoolManager`, `AutoWaterShooter`, `WaterProjectile`, ke-4 kelas rintangan beserta kolisi logisnya di `Assets/2. Script/`, aset visual di `Assets/3. Arts/`, dan mekanik padamkan api (`FireHP`).
3. **Milestone 3 — Endless Loop & Balancing:** Implementasi `TrackSpawner` (pola terjamin lolos), `DifficultyManager`, `ScoreComboManager`, dan `WaterPickup` di `Assets/2. Script/`.
4. **Milestone 4 — UI, Polish & Uji Hardware:** Pemasangan `HudController` & `TiltIndicatorUI` (`Assets/4. UI/`), SFX semprotan air/api/uap & BGM (`Assets/5. Audio/`), *screen shake*, serta pengujian langsung di Arduino `COM17` untuk menyempurnakan sudut ambang (`±20°–22°`).