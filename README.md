# 💼 Financial CRM Enterprise

C# ve Windows Forms teknolojileri kullanılarak; **N-Tier (Çok Katmanlı) Mimari**, **ASP.NET Core Web API (.NET 8.0)** ve **OOP (Nesne Yönelimli Programlama)** prensipleriyle geliştirilmiş, dağıtık (**Client-Server**) altyapıya sahip Kurumsal Finans ve Müşteri İlişkileri (CRM) Yönetim Sistemi.

Küçük ve orta ölçekli işletmelerin (KOBİ) gelir-gider takiplerini, fatura yönetimlerini ve banka hareketlerini güvenli bir ortamda yönetebilmesi amacıyla tasarlanmıştır. Veritabanı erişimi istemci arayüzünden tamamen izole edilerek arka planda çalışan **RESTful API** sunucusuna devredilmiştir.

---

## 🏗️ Sistem Mimarisi ve İstek Akışı

```text
[ FinancialCrm.UI (WinForms) ]
   │  ApiConfig.GetClient() -> Authorization: Bearer <JWT>
   │  Arka Plan Timer (Refresh Token Rotation)
   ▼
[ Microsoft Dev Tunnels / HTTPS ]  (İsteğe bağlı uzaktan erişim)
   │
   ▼
[ FinancialCrm.WebApi (.NET 8.0) ]
   ├── 1. Rate Limiting Middleware (Login -> 429 Too Many Requests)
   ├── 2. JWT Bearer Authentication (ClockSkew = Zero)
   ├── 3. Role-Based Authorization (RBAC: Admin / User -> 403 Forbidden)
   ├── 4. Controllers (Auth, AuditLogs, Users, Banks, BankProcesses, Bills, Categories, Statistics)
   └── 5. AuditHelper (IHttpContextAccessor -> JWT Kimliği + IP Adresi -> AuditLogs)
   │
   ▼
[ Business / DataAccess / Entity ]  (EF6 Database-First + LINQ)
   │
   ▼
[ MS SQL Server (FinancialCrmDb) ]
```

### Katmanlı Yapı (5 Ana Katman)

* **`FinancialCrm.WebApi` (Sunucu):** HTTP/HTTPS isteklerini karşılayan; Rate Limiting, JWT doğrulama, RBAC rol kontrolü, Refresh Token rotasyonu ve Audit Log kayıtlarını yönetip verileri JSON olarak sunan merkezi API katmanı.
* **`FinancialCrm.Entity`:** Veritabanı varlık modellerinin (POCO) ve veri yapılarının yer aldığı katman.
* **`FinancialCrm.DataAccess`:** Entity Framework 6 (Database-First) ve LINQ sorgularıyla veri erişim ve CRUD operasyonlarını yürüten katman.
* **`FinancialCrm.Business`:** Veri erişim katmanından gelen verilerin iş kurallarına (Business Logic) tabi tutulduğu ara katman.
* **`FinancialCrm.UI` (İstemci):** Windows Forms (`FrmLogin`, `FrmDashboard`, `FrmBanks`, `FrmBankProcess`, `FrmBilling`, `FrmCategories`, `FrmSettings`) üzerinde Flat Design ile geliştirilmiş, veritabanından tamamen bağımsız masaüstü istemci. Tüm ağ trafiğini `ApiConfig` sınıfı üzerinden merkezi olarak yürütür.

### Teknoloji Yığını

| Alan | Teknoloji / Araç |
| :--- | :--- |
| **Backend (API)** | C#, ASP.NET Core Web API (.NET 8.0), Swagger / OpenAPI |
| **Frontend (UI)** | Windows Forms (.NET Framework), `HttpClient`, Newtonsoft.Json |
| **Veritabanı & ORM** | MS SQL Server, Entity Framework 6 (Database-First), LINQ |
| **Güvenlik** | JWT (`HMAC-SHA256`), Refresh Token Rotation, `BCrypt.Net-Next`, `.NET 8 Rate Limiting`, RBAC |
| **Ağ & Geliştirme** | Microsoft Dev Tunnels, Git & GitHub |

---

## 🔐 Güvenlik ve Yetkilendirme Mimarisi

Dağıtık istemci-sunucu iletişiminde veri güvenliğini ve izlenebilirliği sağlamak için çok katmanlı savunma mekanizmaları uygulanmıştır:

* **Stateless JWT Authentication (`ClockSkew = TimeSpan.Zero`):** Sunucu tarafında oturum (Session) yükü oluşturmamak için `HMAC-SHA256` algoritmasıyla imzalanmış JWT kullanılır. Login ve Refresh dışındaki tüm uç noktalar `[Authorize]` ile kilitlidir. Süre dolumu toleransı (`ClockSkew`) sıfırlanarak token ömrünün tam vaktinde sonlanması sağlanır.
* **Refresh Token & Token Rotation (`POST /api/Auth/Refresh`):** Giriş başarılı olduğunda JWT Access Token yanında kriptografik rastgele **64 byte (Base64, 88 karakter)** bir Refresh Token üretilir ve 7 günlük son kullanma tarihiyle `Users` tablosuna yazılır. Her yenileme isteğinde eski Refresh Token geçersiz kılınarak yenisi üretilir (**Token Rotation**).
  * WinForms tarafında `ApiConfig.StartAutoRefresh(...)` zamanlayıcısı arka planda token'ı sessizce yeniler ve `FrmDashboard` üst yeşil başlık çubuğundaki canlı durum etiketinde (`lblTokenStatus`) yenileme sayacını, saati ve güncel Refresh Token önizlemesini (ilk 8 karakter) gösterir. Etikete tıklandığında aktif kullanıcı, rol ve maskeli token özeti görüntülenir.
* **Merkezi İstemci Token Yönetimi (`ApiConfig`):** JWT, Refresh Token, kullanıcı adı ve rol bilgisi istemci RAM'inde tutulur. Tüm formlar doğrudan `new HttpClient()` yerine `ApiConfig.GetClient()` metodunu çağırarak `Authorization: Bearer <token>` başlığını otomatik ekler.
* **Brute-Force Koruması / Rate Limiting (`429 Too Many Requests`):** `.NET 8.0`'ın yerleşik `Microsoft.AspNetCore.RateLimiting` (`FixedWindowLimiter`) altyapısıyla `POST /api/Auth/Login` ucuna **IP bazlı 1 dakikada en fazla 5 istek** sınırı konulmuştur (`X-Forwarded-For` / `RemoteIpAddress` destekli). 6. denemede sunucu `429 Too Many Requests` ve JSON uyarı mesajı döndürür. `FrmLogin` ekranı `.NET Framework` uyumlu `(int)response.StatusCode == 429` kontrolüyle kullanıcıya uyarı penceresi gösterir (`401` ile ayrıştırılmış olarak). Arka plan yenilemelerinin engellenmemesi için `/Refresh` ucu bu limitten hariç tutulmuştur.
* **Audit Logging (Denetim Kaydı) & IP İzleme:** `AuditHelper`, `IHttpContextAccessor` üzerinden istemci IP adresini (`X-Forwarded-For` öncelikli, `::1` değeri `127.0.0.1 (Localhost)` olarak normalize edilir) ve doğrulanmış JWT token'daki kullanıcı kimliğini (`User.Identity?.Name`) okuyarak `LOGIN`, `CREATE`, `UPDATE` ve `DELETE` işlemlerini milisaniye hassasiyetli `DATETIME` damgasıyla `AuditLogs` tablosuna kaydeder.
  * Kullanıcı adı istemciden parametre olarak alınmadığı için kayıt manipülasyonu engellenir.
  * Tablo şişmesini önlemek amacıyla `/Refresh` istekleri denetim loguna yazılmaz.
  * *Mimari Not:* Dış ağ gecikmesi ve CGNAT sapmaları oluşturmamak adına bu sürümde yalnızca IP adresi kaydedilmektedir; gelecek sürümde yerel GeoIP veritabanı (örn. MaxMind) entegrasyonuna uygundur.
* **Yöneticiye Özel Log Görüntüleme (`AuditLogsController`):** `GET /api/AuditLogs` uç noktası `[Authorize(Roles = "Admin")]` ile korunur ve en güncel 50 hareketi tarih sırasına göre JSON olarak döndürür.
* **BCrypt (Salted) Parola Kriptolama & Şeffaf Geçiş:** Şifreler `NVARCHAR(255)` sütununda her kullanıcıya özel tuz (Salt) içeren **BCrypt** özeti olarak saklanır. `$2` öneki kontrolü sayesinde eski düz metin şifreler ilk başarılı girişte otomatik olarak BCrypt hash'ine dönüştürülür. `GET /api/Users` yanıtlarında şifre alanları `********` olarak maskelenir.
* **Rol Bazlı Yetkilendirme (RBAC):** `Admin` ve `User` rolleri ayrılmıştır. Kullanıcı yönetimi (`UsersController`) ve denetim kayıtları (`AuditLogsController`) yalnızca `Admin` rolüne açıktır; standart `User` erişim denemeleri sunucu tarafında **`403 Forbidden`** ile reddedilir ve arayüzdeki yönetim kontrolleri kilitlenir.

---

## 📡 API Uç Noktaları Özeti

| Controller / Route | Yetki | Ek Özellikler |
| :--- | :--- | :--- |
| `POST /api/Auth/Login` | Anonim | `[EnableRateLimiting("login")]` (5 istek/dk), BCrypt doğrulama, JWT + Refresh Token üretimi, `LOGIN` Audit Log |
| `POST /api/Auth/Refresh` | Refresh Token | Token Rotation, Rate Limit ve Audit Log dışı |
| `GET /api/AuditLogs` | `Admin` | En güncel 50 denetim kaydı (`Username`, `Action`, `Endpoint`, `IpAddress`, `LogDate`) |
| `/api/Users` | `Admin` | Kullanıcı CRUD, GET yanıtlarında şifre maskeleme (`********`), Audit Log |
| `/api/Banks` | `[Authorize]` | Banka hesapları CRUD ve bakiye yönetimi |
| `/api/BankProcesses` | `[Authorize]` | Gelen/giden banka hareketleri |
| `/api/Bills` | `[Authorize]` | Fatura/gider CRUD işlemleri ve Audit Log |
| `/api/Categories` | `[Authorize]` | Harcama kategorileri CRUD işlemleri ve Audit Log |
| `/api/Statistics` | `[Authorize]` | Dashboard özet kartları ve grafik verileri (LINQ) |

---

## 🗄️ Veritabanı Şeması (`FinancialCrmDb`)

Güncel kurulum scripti **`DatabaseScripts/FinancialCrmDb_Yedek.sql`** konumundadır. 7 tablodan oluşur:

| Tablo | Açıklama | Önemli Sütunlar / İlişkiler |
| :--- | :--- | :--- |
| `Users` | Kullanıcı hesapları ve oturum yenileme | `Password` (`NVARCHAR(255)`), `Role` (`DEFAULT 'User'`), `RefreshToken`, `RefreshTokenExpiry` |
| `AuditLogs` | Denetim kayıtları | `LogId`, `Username`, `Action`, `Endpoint`, `LogDate` (`DEFAULT GETDATE()`), `IpAddress` |
| `Banks` | Banka tanımları ve bakiyeler | `BankId` (PK), `BankAccountNumber`, `BankTitle`, `BankBalance` |
| `BankProcesses` | Banka hesap hareketleri | `BankId` → `Banks(BankId)` (Foreign Key) |
| `Bills` | Fatura ve düzenli ödemeler | `BillId` (PK), `BillTitle`, `BillAmount`, `BillPeriod` |
| `Categories` | Harcama kategorileri | `CategoryId` (PK), `CategoryName` |
| `Spendings` | Harcama kayıtları | `CategoryId` → `Categories(CategoryId)` (Foreign Key) |

---

## ⚙️ Demo ve Canlı Ortam (Production) Ayarları

Sunum ve canlı test sırasında güvenlik mekanizmalarının hızlıca gözlemlenebilmesi için süre parametreleri aşağıdaki gibi ayarlanmıştır; canlı kullanımda tek satırlık değişikliklerle güncellenebilir:

| Ayar | Dosya | Mevcut Demo Değeri | Önerilen Canlı Değer |
| :--- | :--- | :--- | :--- |
| **Otomatik Token Yenileme** | `FinancialCrm.UI/ApiConfig.cs` | `10000` ms (10 sn) | `900000` ms (15 dk) – `3600000` ms (1 saat) |
| **Access Token (JWT) Ömrü** | `FinancialCrm.WebApi/Controllers/AuthController.cs` | `AddMinutes(2)` | `AddMinutes(30)` – `AddHours(2)` |
| **Refresh Token Ömrü** | `FinancialCrm.WebApi/Controllers/AuthController.cs` | `AddDays(7)` | `AddDays(7)` – `AddDays(14)` |
| **Login Rate Limit** | `FinancialCrm.WebApi/Program.cs` | `PermitLimit = 5`, `1 dk` | `PermitLimit = 5`, `1–5 dk` |

---

## 💻 Kurulum ve Çalıştırma

### 1. Veritabanı Kurulumu (MS SQL Server)
1. SSMS üzerinde **`DatabaseScripts/FinancialCrmDb_Yedek.sql`** dosyasını açıp çalıştırın (**F5**). Script, `FinancialCrmDb` veritabanı mevcut değilse otomatik oluşturur, tüm tabloları ve başlangıç verilerini yükler.
   *(Mevcut eski bir `FinancialCrmDb` kurulumunuz varsa çakışma yaşamamak için önce eski veritabanını kaldırın veya sadece `AuditLogs` / `Users` sütun ekleme sorgularını çalıştırın.)*
2. `FinancialCrm.DataAccess/App.Config` (ve varsa Web API bağlantı yapılandırması) içindeki SQL Server adını kendi makinenizdeki örnek adıyla (örn. `.\SQLEXPRESS`) eşleştirin.

### 2. İstemci (UI) API Adresi
* `FinancialCrm.UI/ApiConfig.cs` içindeki `BaseUrl` değerini, sonunda `/` olmadan çalışan `FinancialCrm.WebApi` HTTPS adresine veya aktif **Microsoft Dev Tunnels** adresine ayarlayın.

### 3. Çalıştırma
1. `FinancialCrmEnterprise.sln` dosyasını Visual Studio ile açın.
2. Solution üzerinde sağ tık → **Configure Startup Projects...** → **Multiple startup projects** seçeneğini işaretleyip **`FinancialCrm.WebApi`** ve **`FinancialCrm.UI`** projelerini **Start** konumuna alın.
3. **`F5`** ile projeyi başlatın; API Swagger arayüzü ve WinForms giriş ekranı eş zamanlı açılır.

---

## 🧪 Güvenlik Doğrulama Senaryoları

| Senaryo | Beklenen Sonuç |
| :--- | :--- |
| Yetkisiz (tokensız) API çağrısı | `401 Unauthorized` |
| Standart `User` rolü ile `GET /api/Users` veya `GET /api/AuditLogs` | `403 Forbidden` |
| `POST /api/Auth/Login` ucuna 1 dakikada 6. deneme | `429 Too Many Requests` + WinForms uyarı penceresi |
| Giriş ve CRUD işlemi sonrası `GET /api/AuditLogs` (`Admin`) | Kullanıcı, işlem tipi, endpoint, IP ve milisaniyeli tarih kaydı |
| Dashboard açıkken 10 sn bekleme | Üst başlıkta sayaç artışı ve yeni `RefreshToken` değeri (Rotation) |

---

## 🚀 Geliştirme Yol Haritası (Roadmap)

- [x] N-Tier (5 katmanlı) mimari iskeletinin kurulması.
- [x] Temel WinForms UI (Flat Design) ekranlarının oluşturulması.
- [x] **Dağıtık Mimariye Geçiş:** İstemci (`FinancialCrm.UI`) ve Sunucu (`FinancialCrm.WebApi`) ayrımı.
- [x] API tabanlı Stateless JWT (`HMAC-SHA256`) Login altyapısı ve `ClockSkew = Zero` ayarı.
- [x] LINQ sorgularıyla desteklenmiş dinamik Dashboard grafiklerinin API üzerinden beslenmesi.
- [x] Kategori, Bankalar, Banka Hareketleri ve Fatura/Gider modüllerinin API'ye bağlanması.
- [x] Tüm WinForms formlarının `ApiConfig` üzerinden merkezi `Bearer Token` yapısına entegrasyonu.
- [x] **BCrypt (Salted)** kriptolama, şeffaf geçiş migrasyonu ve parola maskeleme (`********`).
- [x] **RBAC (`Admin` / `User`)** sunucu ve istemci taraflı yetkilendirme kontrolleri.
- [x] Brute-Force saldırılarına karşı `.NET 8` **Rate Limiting (`429 Too Many Requests`)** ve WinForms hata yönetimi.
- [x] IP takipli **Audit Log (`AuditLogs`)** altyapısı ve `Admin`-only `GET /api/AuditLogs` uç noktası.
- [x] **Refresh Token & Token Rotation** mekanizması, 10 sn arka plan yenileme zamanlayıcısı ve canlı Dashboard göstergesi.
- [x] Çapraz ortam kurulumu için güncel şema + veri SQL yedek scripti (`FinancialCrmDb_Yedek.sql`).
- [ ] CORS politikası ve **Global Exception Middleware** ile sunucu hata detaylarının gizlenmesi.
- [ ] JWT gizli anahtarının `User Secrets` / ortam değişkenleri (Environment Variables) üzerinden yönetilmesi.
- [ ] Çıkış (Logout) ucu ile sunucu tarafında aktif Refresh Token iptali (Revocation).
- [ ] Yerel GeoIP veritabanı (örn. MaxMind) ile Audit Log konum çözümlemesi.
