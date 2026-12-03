# Behavior Bridge — Tasarım (spec)

Tarih: 2026-12-03 · Kaynak: grilling oturumu (Claude Code)

## Amaç

Claude Code'un (ve `unity` CLI'ı çalıştırabilen her ajanın) Unity Behavior paketinin
graph'larını **editör açıkken** okuyup düzenleyebilmesi. Her Unity 6 projesine eklenebilen
ayrı bir paket. Yeni node tipi (C# `Action`/`Condition` sınıfı) yazmak kapsamda ama ek araç
gerektirmez; Claude dosyayı zaten yazar.

Kapsam dışı: oyun çalışırken LLM'e soru soran node'lar (runtime AI).

## İsimler

| Ne | Değer |
| --- | --- |
| GitHub reposu | `MertKardas/behavior-bridge` |
| Yerel klasör | `D:\Unity Projects\behavior-bridge` |
| UPM paketi | `com.sharkadius.behavior-bridge` (görünen ad: Behavior Bridge) |
| Claude Code plugin'i | `behavior-bridge`, aynı repoda; `sharkadius` marketplace'inde listelenir (repo `MertKardas/skills`), kurulum `behavior-bridge@sharkadius` |
| Lisans | MIT |

Repo kökü = paket kökü. Geliştirici dokümanları `Docs~/` altında (Unity `~` ile biten
klasörleri içe aktarmaz).

## Bağımlılıklar ve sürümler

- Unity 6+ (`6000.0`), `com.unity.behavior` 1.x, `com.unity.pipeline` 1.x.
- Geliştirme sürümleri: Unity 6000.5.9f1, `com.unity.behavior` 1.0.17, `com.unity.pipeline` 1.0.0.
- İkisi de Unity Terms of Service altında: **bağımlılık olarak** kullanılır, **kodları repoya
  kopyalanmaz** (Muse'un `BranchGeneratorUtility.cs` dahil; yalnızca davranış referansı).
- `unity` CLI kurulumu README'de hâlâ `UNITY_CLI_CHANNEL=beta` ile anlatılıyor — README'de not edilir.

## Mimari

```
Claude Code ──shell──> unity CLI ──HTTP──> com.unity.pipeline (editör içinde)
                                             │ [CliGroupCommand("behavior", …)]
                                             ▼
                              com.sharkadius.behavior-bridge (Editor)
                                             │ internal API (asmref ile)
                                             ▼
                              com.unity.behavior Authoring (GraphAsset, NodeModel…)
```

- **Köprü:** kendi MCP sunucumuz yok. Komutlar `com.unity.pipeline`'ın
  `[CliGroupCommand]` mekanizmasıyla `behavior` grubuna kaydedilir; Claude bunları
  `unity command behavior <isim>` ile çağırır ve `/api/commands` ile keşfeder.
- **Internal erişim:** Behavior'ın authoring API'si (`BehaviorAuthoringGraph`, `GraphAsset`,
  `NodeModel`, `PortModel`, `NodeRegistry`, `BlackboardAsset`…) `internal`.
  `Unity.Behavior.Authoring` bütün diğer Behavior assembly'lerinin friend'i. Editör kodumuz
  bir `.asmref` ile bu assembly'nin içine derlenir.
  - **Doğrulanmamış varsayım:** asmref'in registry'den gelen değiştirilemez bir pakete
    çalışması. Planın ilk görevi bunu dener. Başarısızsa yedek yol: reflection.
- **Kullanılacak paket API'si** (1.0.17): `GraphAsset.CreateNode`, `DeleteNode`, `ConnectEdge`,
  `DeleteEdge`, `MarkUndo`, `SetAssetDirty`, `SaveAsset`;
  `BehaviorAuthoringGraph.BuildRuntimeGraph(forceRebuild)`; `NodeRegistry.GetInfo` /
  `GetInfoFromTypeID`; `BehaviorGraphNodeModel.SetField`; `BlackboardAsset.Variables`.

## Komutlar (v1)

Grup: `behavior`. Çıktılar JSON (pipeline'ın kendi formatı). Node'lar ve değişkenler
GUID'leriyle adreslenir.

| Komut | Tür | Ne yapar |
| --- | --- | --- |
| `list_graphs` | okuma | Projedeki Behavior Graph asset'lerinin yolu ve adı |
| `read_graph` | okuma | Node'lar (GUID, tip, alan değerleri, bağlı değişkenler), bağlantılar, çocuklar |
| `list_node_types` | okuma | Eklenebilecek node tipleri (projedeki custom node'lar dahil), alanlarıyla |
| `read_blackboard` | okuma | Graph'ın Blackboard değişkenleri (GUID, ad, tip, değer) |
| `create_graph` | yazma | Yeni boş graph asset'i |
| `add_node` | yazma | Tip + (isteğe bağlı) bağlanacak port/ebeveyn; basit otomatik konum |
| `delete_node` | yazma | Node'u ve bağlantılarını sil |
| `connect` / `disconnect` | yazma | İki port arasında bağlantı |
| `set_field` | yazma | Alana sabit değer ya da Blackboard değişkeni bağla |
| `add_variable` / `remove_variable` | yazma | Blackboard değişkeni |

Kapsam dışı (v1): subgraph'lar, event channel'lar, görsel yerleşim/düzenleme, toplu işlem
(pipeline'ın `job batch`'i zaten var).

## Davranış kuralları

1. Her yazma komutu sonunda: `MarkUndo` (editörde Ctrl+Z), `BuildRuntimeGraph`, `SaveAsset`.
2. **Önce doğrula, sonra yaz:** tip, GUID, alan adı, değer tipi hepsi kontrol edilir; bir hata
   varsa graph'a dokunulmadan hata döner. Yarım yazma yok.
3. Play Mode'da yazma komutları reddedilir.
4. Değiştirilen graph Behavior Graph penceresinde açıksa pencere yenilenir; yenilenemiyorsa
   komut "önce pencereyi kapat" hatasıyla reddedilir (sessiz veri kaybı yok).
5. `com.unity.behavior` sürümü test edilenden farklıysa her komut sonucunda uyarı döner.
6. Ana geri dönüş yolu git; paket ayrı yedek almaz.

## Claude Code tarafı

Repoda tek bir skill (`SKILL.md`), plugin olarak paketlenir: komutlar ve tipik akış
(`list_node_types` → `read_graph` → düzenle → `read_graph` ile doğrula). Skill, komut
setiyle aynı commit'te güncellenir.

## Test

- Paket kendi EditMode testlerini taşır: graph oluştur → node ekle → bağla → alan yaz →
  yeniden derle → oku ve doğrula; doğrulama hatalarında graph'ın değişmediği.
- Gerçek kullanım: Sharkadula-2D-TopDown'da ayrı bir branch'te paket `file:` referansıyla
  eklenir (orada `com.unity.pipeline` kurulu; `EnemyController` bir graph bekliyor).
  Testler `testables` ile o projede koşar. Ayrı bir Unity projesi oluşturulmaz.

## Açık riskler

- Internal API: Behavior 1.x içindeki bir güncelleme paketi bozabilir (kural 5 ve testler bunu
  görünür kılar).
- asmref varsayımı doğrulanmadı (planın ilk görevi).
- `unity` CLI beta kanalında.
