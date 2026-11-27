# Product Requirements Document (PRD)
**Nama Proyek:** Aplikasi Android Augmented Reality Pengenalan Komponen Laptop (MDLC)  
**Peneliti:** Sajudin Ma'ruf (NPM: 2314372028)  
**Basis Dokumen:** [proposal-ta-sajudin-3.pdf](proposal/proposal-ta-sajudin-3.pdf), [Sempro-Sajudin-Maruf-2.pptx](proposal/Sempro-Sajudin-Maruf-2.pptx)

---

## 1. Ringkasan Eksekutif
Aplikasi Android berbasis **Augmented Reality (AR) markerless** yang memungkinkan pengguna (mahasiswa, teknisi pemula, pelajar, dan masyarakat umum) memvisualisasikan model 3D laptop beserta komponen internalnya pada permukaan nyata tanpa membutuhkan unit laptop fisik maupun marker cetak. Setiap komponen dapat diinteraksikan untuk melihat informasi terpusat berupa **nama, fungsi, cara perawatan, ciri-ciri kerusakan, serta tautan rujukan daring** (artikel, blog, video YouTube).

> **Catatan Kepatuhan Ruang Lingkup:** Aplikasi berfungsi murni sebagai **media informasi dan edukasi**, **bukan** alat diagnosis kerusakan otomatis terhadap perangkat pengguna.

---

## 2. Tujuan & Sasaran Pengguna
### Tujuan
1. Menyediakan visualisasi 3D interaktif komponen internal laptop berbasis AR markerless (*plane detection*) di Android.
2. Menyajikan informasi komponen terpusat (nama, fungsi, perawatan, ciri kerusakan, rujukan) melalui interaksi langsung pada model 3D.
3. Menyediakan fitur *scan* pengenalan objek terdaftar khusus untuk studi kasus unit laptop mitra.
4. Memastikan seluruh fitur lulus pengujian fungsional (**Black Box Testing**).

### Target Pengguna
- Mahasiswa Teknologi Informasi / Teknik Informatika
- Teknisi pemula & siswa kejuruan
- Mitra penelitian (pengenalan unit laptop tanpa pembongkaran fisik)
- Pengguna awam yang ingin mengenal komponen dan perawatan laptop

---

## 3. Ruang Lingkup (Scope)
### In-Scope (Termasuk)
- Platform **Android** (output akhir berupa `.apk`).
- Engine **Unity 6 (`6000.6.9f1`)** dengan **AR Foundation + ARCore XR Plugin**.
- Pengolahan aset 3D menggunakan **Blender 5.3.0** (pemisahan komponen, skala meter, orientasi, konversi `.fbx`).
- **Mode 1 — AR Markerless (*Plane Detection*):** Pilih model laptop dari menu → deteksi permukaan datar → tempatkan model 3D → rotasi, zoom, *exploded view* (buka komponen), dan ketuk komponen.
- **Mode 2 — Scan Objek Terdaftar (Studi Kasus Mitra):** Menggunakan *AR Tracked Image* (`ARTrackedImageManager`) pada bagian/label khas unit laptop mitra untuk memunculkan model 3D komponen di atas unit terdaftar.
- **Modal Informasi Komponen:** Nama, fungsi, cara perawatan, ciri-ciri kerusakan, dan tombol buka tautan rujukan eksternal (`Application.OpenURL`).
- Komponen utama minimal: **Prosesor (CPU), RAM, Penyimpanan (SSD/HDD), Baterai, Mainboard/Motherboard, Sistem Pendingin, Layar/LCD, Keyboard/Touchpad & I/O**.

### Out-of-Scope (Tidak Termasuk)
- Versi iOS.
- Sistem backend / server / database online tersendiri (seluruh data komponen disimpan lokal di dalam aplikasi).
- Pengukuran akurasi pengenalan objek secara statistik.
- Fitur diagnosis kerusakan otomatis (seperti inferensi *forward chaining*).
- Penggunaan marker cetak konvensional untuk mode utama.

---

## 4. Alur Pengguna (*User Flow*)
1. **Halaman Utama (Home):**
   - Tombol **Pilih Model Laptop (AR Markerless)**
   - Tombol **Scan Unit Mitra**
   - Tombol **Panduan Penggunaan**
   - Tombol **Tentang Aplikasi**
   - Tombol **Keluar**
2. **Alur AR Markerless:**
   - Pilih model laptop dari daftar katalog → masuk ke scene AR.
   - Arahkan kamera ke permukaan datar (meja/lantai) → indikator *plane* muncul.
   - Tap layar untuk menempatkan model 3D laptop.
   - Gunakan kontrol AR: **Exploded View (Buka Komponen)**, **Reset Posisi**, **Rotasi & Pinch-to-Zoom**.
   - Tap salah satu komponen 3D (mis. RAM) → komponen ter-*highlight* → **Modal Informasi** terbuka.
   - Baca tab/bagian: *Fungsi*, *Cara Perawatan*, *Ciri Kerusakan*, dan *Rujukan* (klik link untuk membuka browser/YouTube).
3. **Alur Scan Unit Mitra:**
   - Masuk ke mode Scan Mitra → arahkan kamera ke area terdaftar pada unit laptop mitra.
   - Saat terdeteksi, model 3D komponen internal muncul sejajar di atas laptop → pengguna dapat tap komponen untuk membuka Modal Informasi yang sama.

---

## 5. Kebutuhan Fungsional (Functional Requirements)
| ID | Fitur | Deskripsi | Prioritas |
|---|---|---|---|
| FR-01 | Menu Utama & Navigasi | Menampilkan menu utama, panduan, tentang aplikasi, dan keluar | Wajib |
| FR-02 | Katalog Model Laptop | Menampilkan pilihan model laptop yang tersedia untuk mode AR | Wajib |
| FR-03 | Plane Detection & Placement | Mendeteksi bidang datar dan menempatkan model 3D laptop tanpa marker | Wajib |
| FR-04 | Manipulasi Objek 3D | Mendukung rotasi (drag), skala (pinch), dan *exploded view* komponen | Wajib |
| FR-05 | Identifikasi & Highlight Komponen | Raycast tap pada collider komponen memberi *highlight* visual & memilih komponen | Wajib |
| FR-06 | Modal Informasi Komponen | Menampilkan nama, fungsi, cara perawatan, ciri kerusakan, dan rujukan | Wajib |
| FR-07 | Tautan Rujukan Daring | Membuka artikel/blog/YouTube rujukan melalui browser perangkat | Wajib |
| FR-08 | Scan Unit Terdaftar Mitra | Mendeteksi target terdaftar unit mitra dan menampilkan overlay komponen 3D | Wajib |

---

## 6. Kebutuhan Non-Fungsional (Non-Functional Requirements)
- **Target OS:** Android minimal API Level 24 (Android 7.0) yang mendukung **Google Play Services for AR (ARCore)** (target SDK terbaru sesuai Unity 6 / Android SDK 34+).
- **Performa:** Frame rate stabil ≥ 30 FPS saat merender 1 model laptop di perangkat Android kelas menengah; *polycount* model laptop dioptimalkan (< 80.000 triangles).
- **Ukuran & Kemandirian:** Aplikasi dapat dijalankan secara offline untuk visualisasi 3D & informasi teks; koneksi internet hanya dibutuhkan saat membuka tautan rujukan eksternal.
- **Maintainability:** Data komponen dipisah dari kode (JSON + ScriptableObject), sehingga penambahan model laptop atau komponen baru tidak memerlukan perubahan logika C#.

---

## 7. Rencana Pengujian (Black Box Testing)
Setiap fitur pada tabel FR-01 s.d. FR-08 akan diuji dengan skenario input-output tanpa menelaah kode program:
1. Tombol navigasi Menu Utama (Mulai AR, Scan Mitra, Panduan, Tentang, Keluar).
2. Pemilihan model laptop pada menu katalog.
3. Deteksi permukaan datar & penempatan objek 3D laptop.
4. Interaksi *Exploded View*, rotasi, dan zoom pada objek 3D.
5. Ketuk komponen (Prosesor, RAM, Penyimpanan, Baterai, dll.) memunculkan Modal Informasi yang sesuai.
6. Klik tautan rujukan membuka URL di browser/aplikasi terkait.
7. Pemindaian objek terdaftar mitra memunculkan model komponen 3D.
