# 💼 Financial CRM Enterprise

C# ve Windows Forms teknolojileri kullanılarak, **N-Tier (Çok Katmanlı) Mimari**, **ASP.NET Core Web API (.NET 8)** ve **OOP (Nesne Yönelimli Programlama)** prensipleriyle geliştirilen, dağıtık (Client-Server) altyapıya sahip Kurumsal Finans ve Müşteri İlişkileri (CRM) Yönetim Sistemi.

Bu proje, küçük ve orta ölçekli işletmelerin (KOBİ) gelir-gider takiplerini, fatura yönetimlerini ve banka hareketlerini güvenli bir altyapıda yönetebilmeleri amacıyla tasarlanmıştır. Veritabanı işlemleri arayüzden tamamen izole edilerek arka planda çalışan RESTful API sunucusuna devredilmiştir.

## 🏗️ Proje Mimarisi ve Teknoloji Yığını

Proje, spagetti kod oluşumunu engellemek, sürdürülebilirliği sağlamak ve farklı platformlara (Web/Mobil) entegrasyona hazır olmak adına **5 ana katmana** bölünmüştür:

- **FinancialCrm.WebApi (Sunucu):** İstemciden (UI) gelen HTTP/HTTPS isteklerini karşılayan, JWT kimlik doğrulama ve rol kontrollerini yürüten, veritabanı işlemlerini yönetip sonuçları JSON formatında dışa aktaran API santrali.
- **FinancialCrm.Entity:** Veritabanı nesnelerinin (POCO) ve modellerin bulunduğu katman.
- **FinancialCrm.DataAccess:** Entity Framework 6 (Database-First) ve LINQ kullanılarak CRUD operasyonlarının yürütüldüğü veri erişim katmanı.
- **FinancialCrm.Business:** Veri erişim katmanından gelen verilerin iş mantığına (Business Logic) sokulduğu katman.
- **FinancialCrm.UI (İstemci):** Windows Forms ve Flat Design prensipleriyle tasarlanan, veritabanından tamamen bağımsız, API ile `HttpClient` ve merkezi `Bearer Token` yönetimi üzerinden haberleşen masaüstü istemci katmanı.

**Kullanılan Teknolojiler:**
- C# & ASP.NET Core Web API (.NET 8.0)
- Windows Forms (.NET)
- MS SQL Server & Entity Framework 6 (LINQ)
- JWT (JSON Web Token - HMAC-SHA256) & BCrypt.Net-Next
- Newtonsoft.Json & DTO (Data Transfer Object) Mimarisi
- Git & GitHub (Sürüm Kontrolü)

## 🔐 Güvenlik ve Yetkilendirme Mimarisi

Dağıtık istemci-sunucu yapısında veri güvenliğini sağlamak için çok katmanlı güvenlik mekanizmaları uygulanmıştır:

- **Stateless JWT Authentication:** Sunucu tarafında oturum (Session) yükü oluşturmamak adına `HMAC-SHA256` ile imzalanmış, 2 saat geçerlilik süresine sahip JWT altyapısı kurulmuştur. Login dışındaki tüm API uç noktaları `[Authorize]` ile korunmaktadır.
- **Merkezi İstemci Token Yönetimi (`ApiConfig`):** WinForms tarafında giriş başarılı olduğunda üretilen JWT ve kullanıcı rolü RAM'de tutulur; tüm formlardaki API istekleri `ApiConfig.GetClient()` fabrikası üzerinden otomatik `Authorization: Bearer <token>` başlığıyla gönderilir.
- **BCrypt Parola Kriptolama & Şeffaf Geçiş:** Kullanıcı şifreleri veritabanında her kullanıcıya özel rastgele tuz (Salt) üreten **BCrypt** algoritmasıyla hash'lenmiş (`NVARCHAR(255)`) olarak saklanır. `GET /api/Users` yanıtlarında parola alanları maskelenerek (`********`) ağ üzerinden veri sızıntısı engellenir.
- **Rol Bazlı Yetkilendirme (RBAC):** Kullanıcılar `Admin` ve `User` rollerine ayrılmıştır. Kullanıcı yönetimi uç noktaları `[Authorize(Roles = "Admin")]` ile sınırlandırılmış olup, yetkisiz erişim denemeleri sunucu tarafında `403 Forbidden` ile reddedilir ve istemci arayüzünde yönetim kontrolleri otomatik kilitlenir.

## 🚀 Geliştirme Yol Haritası (Roadmap)

- [x] N-Tier mimari iskeletinin kurulması.
- [x] Temel UI (Kullanıcı Arayüzü) tasarımlarının oluşturulması.
- [x] **Dağıtık Mimariye Geçiş:** İstemci (WinForms) ve Sunucu (Web API) ayrımının yapılması.
- [x] API tabanlı Stateless JWT Login altyapısının kurulması.
- [x] LINQ sorguları ile desteklenmiş dinamik Chart (Grafik) Dashboard'unun API üzerinden beslenmesi.
- [x] Kategori, Bankalar, Banka Hareketleri ve Fatura/Gider modüllerinin (Tam kapsamlı CRUD) API'ye bağlanması.
- [x] Tüm WinForms formlarının merkezi `Bearer Token` yapısına entegre edilmesi.
- [x] **BCrypt (Salted)** kriptografik şifreleme ve **RBAC (`Admin` / `User`)** yetkilendirmelerinin tamamlanması.
- [ ] Brute-Force saldırılarına karşı `.NET 8` Rate Limiting (`429 Too Many Requests`) entegrasyonu.
- [ ] CORS politikası ve Global Exception Middleware ile sunucu hata detaylarının gizlenmesi.

**Not: Bu repo, geliştirme süreci boyunca düzenli commit'ler ile güncellenmektedir.**
