# Behavior Bridge Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Claude Code'un `unity command behavior …` ile Unity Behavior graph'larını editör açıkken okuyup düzenlemesini sağlayan UPM paketi.

**Architecture:** İki derleme birimi. `Editor/Core/` bir `.asmref` ile `Unity.Behavior.Authoring` içine derlenir ve Behavior'ın internal authoring API'sini çağıran public bir cephe (`Sharkadius.BehaviorBridge.GraphOps` ve DTO'lar) sunar. `Editor/Commands/` kendi asmdef'inde (`Sharkadius.BehaviorBridge.Editor`) durur; `com.unity.pipeline`'ın `[CliGroupCommand]` komutlarıyla bu cepheyi `behavior` grubunda yayınlar. asmref, hedef assembly'nin referanslarıyla derlendiği için pipeline'a bağımlı kod Core'a giremez — ayrım bu yüzden.

**Tech Stack:** Unity 6000.5.9f1, C#, `com.unity.behavior` 1.0.17, `com.unity.pipeline` 1.0.0, NUnit (Unity Test Framework, EditMode).

**Spec:** `Docs~/superpowers/specs/2026-12-03-behavior-bridge-design.md`

## Global Constraints

- Paket adı `com.sharkadius.behavior-bridge`, görünen ad `Behavior Bridge`, `"unity": "6000.0"`, lisans MIT.
- Bağımlılıklar: `com.unity.behavior` `1.0.17`, `com.unity.pipeline` `1.0.0`.
- Test edilen Behavior sürümü sabiti: `"1.0.17"`.
- C# namespace: `Sharkadius.BehaviorBridge`. Komut grubu: `behavior`. Komut adları snake_case, parametreler kebab-case (pipeline konvansiyonu).
- Unity'nin kodu repoya kopyalanmaz; `BranchGeneratorUtility.cs` yalnızca okunur.
- Repo kökü = paket kökü; Unity'nin içe aktarmaması gereken her şey `~` ile biten klasörde (`Docs~`, `Skills~`).
- Unity'nin ürettiği `.meta` dosyaları commit'lenir (git URL ile kurulan paket değiştirilemez; meta'sız dosya yok sayılır).
- Host proje: `D:\Unity Projects\Sharkadula-2D-TopDown`, branch `feat/behavior-bridge-host`. Paket orada `"com.sharkadius.behavior-bridge": "file:../../behavior-bridge"` ile ve `"testables": ["com.sharkadius.behavior-bridge"]` ile durur.
- Test komutu (host projede, editör açık): `unity command test run --mode editor --filter-type assembly --filter Sharkadius.BehaviorBridge.Tests` — Task 1'de gerçek bayraklar `unity command test run --help` ile doğrulanır ve bu satır güncellenir.
- Testlerin oluşturduğu asset'ler `Assets/BehaviorBridgeTests_Temp/` altında, `TearDown`'da klasörle birlikte silinir.

## Review Focus

1. **Penceredeki kaydedilmemiş değişiklik:** kullanıcı graph'ı Behavior penceresinde düzenleyip kaydetmemişken (`HasOutstandingChanges == true`) gelen yazma komutu reddedilmeli, graph değişmemeli → Task 2 `Write_RefusesWhenGraphHasOutstandingChanges`.
2. **Geçersiz girdide yarım yazma:** iki girdiden ikincisi geçersizse (ör. `connect`'te var olan kaynak, olmayan hedef) asset hiç değişmemeli → Task 5 `Connect_UnknownTarget_LeavesGraphUnchanged`.
3. **Aynı adlı node tipi:** `list_node_types`'ta iki tip aynı görünen ada sahipse `add_node --type <ad>` belirsizlik hatası vermeli, tam tip adı istemeli → Task 5 `AddNode_AmbiguousName_Throws`.
4. **Kullanımdaki değişkeni silmek:** bir alana bağlı Blackboard değişkeni silinmek istenirse reddedilmeli ve bağlı node'lar sayılmalı → Task 6 `RemoveVariable_LinkedToField_ThrowsAndListsNodes`.
5. **Tipi uymayan değer:** `set_field`'a alan tipine dönüşmeyen değer (int alana `"abc"`) ya da tipi uymayan değişken verilirse hata, graph değişmez → Task 7 `SetField_WrongValueType_Throws`.

---

### Task 1: Paket iskeleti ve asmref denemesi (karar kapısı)

**Files:**
- Create: `package.json`, `LICENSE.md`, `README.md`
- Create: `Editor/Core/Sharkadius.BehaviorBridge.Core.asmref` (hedef: `Unity.Behavior.Authoring`)
- Create: `Editor/Core/BridgeInfo.cs`
- Create: `Editor/Commands/Sharkadius.BehaviorBridge.Editor.asmdef` (Editor-only; refs: `Unity.Behavior.Authoring`, `Unity.Pipeline.Attributes`, `Unity.Pipeline.Editor`)
- Create: `Editor/Commands/BehaviorCommands.cs`
- Create: `Tests/Editor/Sharkadius.BehaviorBridge.Tests.asmdef` (Editor-only; refs: `Unity.Behavior.Authoring`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`; `defineConstraints: ["UNITY_INCLUDE_TESTS"]`, `overrideReferences` + `nunit.framework.dll`)
- Create: `Tests/Editor/BridgeInfoTests.cs`
- Modify (host): `Sharkadula-2D-TopDown/Packages/manifest.json`

**Interfaces:**
- Produces: `public static class BridgeInfo { public const string TestedBehaviorVersion = "1.0.17"; public static string InstalledBehaviorVersion { get; } public static string VersionWarning { get; } }` — `VersionWarning` sürümler aynıysa `null`, değilse `"com.unity.behavior <installed> kurulu; Behavior Bridge <tested> ile test edildi."`.
- Produces: `BehaviorCommands` sınıfı, `const string Group = "behavior"`, ve `static ExitCode Run(CommandContext cmd, Func<object> op)` yardımcısı: `op()` sonucunu `cmd.Result.Write` ile yazar, `VersionWarning` varsa `cmd.Log.Warning`, `BridgeException`'ı `cmd.Log.Error` + `ExitCode.InvalidUsage`'a çevirir. Sonraki bütün komutlar bunu kullanır.

- [ ] **Step 1: Host projede branch aç** — `git -C "D:/Unity Projects/Sharkadula-2D-TopDown" switch -c feat/behavior-bridge-host`; manifest'e paket satırını ve `testables`'ı ekle.
- [ ] **Step 2: Failing test yaz** — `BridgeInfoTests.InstalledVersion_IsReadFromPackageManager`: `Assert.AreEqual("1.0.17", BridgeInfo.InstalledBehaviorVersion)`; `VersionWarning_NullWhenVersionsMatch`: `Assert.IsNull(BridgeInfo.VersionWarning)`.
- [ ] **Step 3: Testi çalıştır, derleme hatasıyla kaldığını gör.**
- [ ] **Step 4: `BridgeInfo`'yu yaz** — sürümü `UnityEditor.PackageManager.PackageInfo.FindForAssembly(typeof(BehaviorAuthoringGraph).Assembly).version`'dan oku. `BehaviorAuthoringGraph` internal'dır: bu satırın derlenmesi asmref'in çalıştığının kanıtıdır.
- [ ] **Step 5: `behavior status` komutunu yaz** — `[CliGroupCommand(Group, "Behavior Bridge ve Behavior paket sürümleri.", Effect = CommandEffect.ReadOnly)] static ExitCode Status(CommandContext cmd)`; `{ tested, installed, warning }` döner.
- [ ] **Step 6: Doğrula** — `unity command script recompile` sonrası: testler PASS; `unity command behavior status` JSON'da `"installed": "1.0.17"`; `unity command test run --help` ile Global Constraints'teki test satırını düzelt.
- [ ] **Step 7: KARAR KAPISI** — Step 4 derlenmezse (asmref, registry'den gelen değiştirilemez pakete uygulanamıyorsa) **dur**: hatayı kullanıcıya göster, planın Core katmanını reflection'a göre yeniden yaz. Devam etme.
- [ ] **Step 8: Commit** — paket repo: `feat: package skeleton, asmref into Behavior authoring, status command` (meta'lar dahil). Host repo: `chore: reference behavior-bridge via file:`.

### Task 2: Ortak yazma çerçevesi ve korumalar

**Files:**
- Create: `Editor/Core/BridgeException.cs`, `Editor/Core/GraphOps.cs`
- Test: `Tests/Editor/WriteGuardTests.cs`, `Tests/Editor/TestGraphs.cs` (yardımcı: `TestGraphs.Create(string name) -> string path` geçici graph oluşturur; Task 4'teki `GraphOps.CreateGraph`'ı kullanır — Task 4'e kadar `ScriptableObject.CreateInstance<BehaviorAuthoringGraph>` + `AssetDatabase.CreateAsset` ile)

**Interfaces:**
- Produces: `public sealed class BridgeException : Exception { public BridgeException(string message) }`
- Produces: `public static partial class GraphOps` ve internal yardımcılar:
  - `internal static BehaviorAuthoringGraph Load(string assetPath)` — yoksa ya da tipi farklıysa `BridgeException("Behavior graph bulunamadı: <path>")`.
  - `internal static void Write(string assetPath, string undoLabel, Action<BehaviorAuthoringGraph> validate, Action<BehaviorAuthoringGraph> mutate)` — sıra: Play Mode kontrolü (`EditorApplication.isPlayingOrWillChangePlaymode` → `"Play Mode'da graph düzenlenemez."`), `Load`, `HasOutstandingChanges` kontrolü (→ `"Graph'ta kaydedilmemiş değişiklik var; önce Behavior penceresinde kaydet ya da geri al."`), `validate(graph)` (yalnızca okur, hata fırlatır), `graph.MarkUndo(undoLabel)`, `mutate(graph)`, `graph.RebuildAndSave()`.
  - Bütün yazma işlemleri (Task 4–7) `Write` üzerinden geçer; doğrulama `validate`'te, değişiklik `mutate`'te.

- [ ] **Step 1: Failing testler** — `Write_RefusesWhenGraphHasOutstandingChanges` (graph.HasOutstandingChanges = true; `Write` → `BridgeException`; `mutate` hiç çağrılmaz), `Write_ValidateThrows_MutateNotCalled_AssetUnchanged` (dosya içeriği öncesi/sonrası aynı), `Write_Success_SavesAndClearsOutstanding` (`mutate` çağrıldı, `HasOutstandingChanges == false`), `Load_UnknownPath_Throws`.
- [ ] **Step 2: Çalıştır, FAIL gör.**
- [ ] **Step 3: `BridgeException`, `GraphOps.Load`, `GraphOps.Write`'ı yaz.**
- [ ] **Step 4: Çalıştır, PASS.**
- [ ] **Step 5: Commit** — `feat: validated write pipeline with play-mode and unsaved-changes guards`.

### Task 3: Okuma komutları

**Files:**
- Create: `Editor/Core/Dtos.cs`, `Editor/Core/GraphOps.Read.cs`
- Modify: `Editor/Commands/BehaviorCommands.cs`
- Test: `Tests/Editor/ReadTests.cs`

**Interfaces:**
- Produces (public alanlı DTO'lar, `Dtos.cs`):
  - `GraphDto { string path; string name; List<NodeDto> nodes; List<VariableDto> variables; }`
  - `NodeDto { string id; string type; string name; float x; float y; List<FieldDto> fields; List<PortDto> ports; }` — `type` = runtime node tipinin `FullName`, `name` = `NodeInfo.Name`.
  - `FieldDto { string name; string type; string value; string variableId; }` — değer bağlıysa `variableId` dolu, `value` null.
  - `PortDto { string name; bool input; List<string> connections; }` — bağlantılar `"<nodeId>:<portName>"`.
  - `VariableDto { string id; string name; string type; string value; }`
  - `NodeTypeDto { string name; string type; string category; string description; List<FieldDto> fields; }`
- Produces: `GraphOps.ListGraphs() -> List<string>` (asset yolları, `t:BehaviorAuthoringGraph`), `GraphOps.ReadGraph(string path) -> GraphDto`, `GraphOps.ReadBlackboard(string path) -> List<VariableDto>`, `GraphOps.ListNodeTypes() -> List<NodeTypeDto>` (`NodeRegistry.NodeInfos`, `HideInSearch` olanlar hariç; alanlar `NodeInfo.Variables`'tan).
- Node ve değişken kimliği her yerde `SerializableGUID.ToString()`.
- Komutlar: `list_graphs`, `read_graph --path`, `read_blackboard --path`, `list_node_types` — hepsi `CommandEffect.ReadOnly`.

- [ ] **Step 1: Failing testler** — yeni graph'ta `ReadGraph` en az bir node döndürür ve her node'un `id`'si boş değil; `ListGraphs` test graph'ının yolunu içerir; `ListNodeTypes` `"Wait"` adlı bir tip ve onun `"Duration"` alanını içerir (adlar Behavior 1.0.17 yerleşik Wait node'undan; Step 2'de gerçek adla teyit et); `ReadBlackboard` yeni graph'ta Behavior'ın varsayılan `Self` değişkenini döndürür (yoksa testi gerçek varsayılana göre düzelt ve nedenini commit mesajına yaz).
- [ ] **Step 2: Çalıştır, FAIL.**
- [ ] **Step 3: DTO'ları ve dört okuma metodunu yaz; değerleri `ToString()` ile, `UnityEngine.Object` değerlerini asset yolu ya da adıyla yaz.**
- [ ] **Step 4: Çalıştır, PASS. `unity command behavior read_graph --path <test graph>` çıktısını gözle kontrol et.**
- [ ] **Step 5: Commit** — `feat: read commands (list_graphs, read_graph, read_blackboard, list_node_types)`.

### Task 4: `create_graph`

**Files:**
- Create: `Editor/Core/GraphOps.Create.cs`
- Modify: `Editor/Commands/BehaviorCommands.cs`, `Tests/Editor/TestGraphs.cs` (artık `GraphOps.CreateGraph` kullanır)
- Test: `Tests/Editor/CreateGraphTests.cs`

**Interfaces:**
- Produces: `GraphOps.CreateGraph(string assetPath) -> GraphDto`. Kurallar: yol `Assets/` ile başlar, `.asset` ile biter, klasör var, dosya yok; aksi `BridgeException`. Oluşturma, paketin `Create > Behavior > Behavior Graph` menüsünün yaptığıyla aynı başlangıç durumunu üretmeli (Start node + Blackboard) — bu yolu paket kaynağında bul ve aynı internal çağrıları kullan.
- Komut: `create_graph --path`, `CommandEffect.Additive`.

- [ ] **Step 1: Failing testler** — `CreateGraph_HasSingleStartNodeAndRuntimeGraph` (tek Start node; `BehaviorAuthoringGraph.GetOrCreateGraph(graph)` null değil), `CreateGraph_ExistingPath_Throws`, `CreateGraph_OutsideAssets_Throws`.
- [ ] **Step 2: Çalıştır, FAIL.**
- [ ] **Step 3: Yaz.**
- [ ] **Step 4: Çalıştır, PASS (Task 2–3 testleri dahil).**
- [ ] **Step 5: Commit** — `feat: create_graph`.

### Task 5: Node ekleme, silme, bağlama

**Files:**
- Create: `Editor/Core/GraphOps.Nodes.cs`
- Modify: `Editor/Commands/BehaviorCommands.cs`
- Test: `Tests/Editor/NodeTests.cs`

**Interfaces:**
- Consumes: `GraphOps.Write`, `GraphOps.ReadGraph`.
- Produces:
  - `GraphOps.AddNode(string path, string type, string parentId = null) -> NodeDto` — `type` önce `NodeInfo.Name` (büyük/küçük harf duyarsız), sonra runtime tipinin `FullName` ile eşleşir; birden çok ad eşleşirse `BridgeException("Belirsiz node tipi '<ad>': <FullName listesi>; tam tip adını kullan.")`. Oluşturma `graph.CreateNode(info.ModelType, pos, parentOutputPort, new object[] { info })`. `parentId` verilirse parent'ın `OutputPort`'una bağlanır ve konum `parent.Position + (0, 150)`; yoksa en alttaki node'un 150 altı.
  - `GraphOps.DeleteNode(string path, string nodeId)` — Start node silinemez.
  - `GraphOps.Connect(string path, string fromId, string toId, string fromPort = "OutputPort", string toPort = "InputPort")` ve aynı imzayla `Disconnect`.
  - Bilinmeyen id/port → `BridgeException`, hepsi `validate` aşamasında.
- Komutlar: `add_node --path --type [--parent]` (Additive), `delete_node --path --node` (Destructive), `connect` / `disconnect --path --from --to [--from-port] [--to-port]` (Idempotent / Destructive).

- [ ] **Step 1: Failing testler** — `AddNode_UnderStart_IsConnected` (ReadGraph'ta Start'ın OutputPort bağlantıları yeni id'yi içerir), `AddNode_UnknownType_Throws`, `AddNode_AmbiguousName_Throws` (iki test node'u: aynı `[NodeDescription(name: …)]`, farklı namespace; `Tests/Editor/Fixtures/` altında), `DeleteNode_RemovesNodeAndEdges`, `DeleteNode_Start_Throws`, `Connect_Then_Disconnect_RoundTrip`, `Connect_UnknownTarget_LeavesGraphUnchanged` (dosya baytları öncesi/sonrası aynı).
- [ ] **Step 2: Çalıştır, FAIL.**
- [ ] **Step 3: Yaz.** Referans: `Authoring/GenerativeAI/Utilities/BranchGeneratorUtility.cs` (okunur, kopyalanmaz).
- [ ] **Step 4: Çalıştır, PASS.**
- [ ] **Step 5: Commit** — `feat: add_node, delete_node, connect, disconnect`.

### Task 6: Blackboard değişkenleri

**Files:**
- Create: `Editor/Core/GraphOps.Blackboard.cs`
- Modify: `Editor/Commands/BehaviorCommands.cs`
- Test: `Tests/Editor/BlackboardTests.cs`

**Interfaces:**
- Produces:
  - `GraphOps.AddVariable(string path, string name, string type, string value = null) -> VariableDto` — desteklenen `type`: `int, float, bool, string, Vector2, Vector3, GameObject, Transform` ve projedeki herhangi bir enum'un tam adı; model `Activator.CreateInstance(typeof(TypedVariableModel<>).MakeGenericType(t))`, `graph.Blackboard.Variables`'a eklenir, ardından `InvokeBlackboardChanged(VariableAdded)`. Aynı ad varsa hata.
  - `GraphOps.RemoveVariable(string path, string variableId)` — herhangi bir node alanı bu değişkene bağlıysa `BridgeException("Değişken <n> node'da kullanılıyor: <id listesi>")`.
  - `internal static object ParseValue(Type t, string s)` — `value` dönüştürücüsü; sayılar `CultureInfo.InvariantCulture` ile, enum `Enum.Parse(ignoreCase)`, `Vector2/3` `"x,y[,z]"`, `GameObject/Transform` asset yolu ya da sahnedeki ad; dönüşmezse `BridgeException("'<s>' <tip> tipine çevrilemedi")`. Task 7 bunu yeniden kullanır.
  - `shortcut: desteklenen değişken tipleri sabit liste; kullanıcı yeni tip istediğinde listeye ekle.`
- Komutlar: `add_variable --path --name --type [--value]` (Additive), `remove_variable --path --variable` (Destructive).

- [ ] **Step 1: Failing testler** — `AddVariable_Int_AppearsInReadBlackboard` (değer `"3"`), `AddVariable_DuplicateName_Throws`, `AddVariable_UnsupportedType_Throws`, `RemoveVariable_Unlinked_Removes`, `RemoveVariable_LinkedToField_ThrowsAndListsNodes` (bağlama Task 7'ye kadar `SetField` internal'ıyla doğrudan yapılır).
- [ ] **Step 2: Çalıştır, FAIL.**
- [ ] **Step 3: Yaz.**
- [ ] **Step 4: Çalıştır, PASS.**
- [ ] **Step 5: Commit** — `feat: add_variable, remove_variable`.

### Task 7: `set_field`

**Files:**
- Create: `Editor/Core/GraphOps.Fields.cs`
- Modify: `Editor/Commands/BehaviorCommands.cs`
- Test: `Tests/Editor/FieldTests.cs`

**Interfaces:**
- Produces: `GraphOps.SetField(string path, string nodeId, string field, string value = null, string variableId = null)` — tam olarak biri verilmeli. Node `BehaviorGraphNodeModel` ya da `ConditionModel` olmalı; alan adı ve tipi `NodeInfo.Variables`'tan. `value` alan tipine `Task 6`'daki aynı dönüştürücüyle çevrilir (tek dönüştürücü: `internal static object ParseValue(Type t, string s)` — Task 6'da yazılır, burada yeniden kullanılır); `variableId` verilirse değişkenin tipi alan tipine atanabilir olmalı, sonra `SetField(name, variableModel, variableModel.Type)`.
- Komut: `set_field --path --node --field [--value] [--variable]`, `CommandEffect.Idempotent`.

- [ ] **Step 1: Failing testler** — `SetField_Literal_ShowsInReadGraph` (Wait `Duration` = `"2.5"`), `SetField_Variable_Links` (`FieldDto.variableId` dolu), `SetField_WrongValueType_Throws` (graph değişmez), `SetField_UnknownField_Throws`, `SetField_BothValueAndVariable_Throws`.
- [ ] **Step 2: Çalıştır, FAIL.**
- [ ] **Step 3: Yaz.**
- [ ] **Step 4: Çalıştır, bütün paket testleri PASS.**
- [ ] **Step 5: Commit** — `feat: set_field`.

### Task 8: Pencere davranışı, skill, README

**Files:**
- Create: `.claude-plugin/plugin.json`, `Skills~/behavior-bridge/SKILL.md`
- Modify: `README.md`

**Interfaces:**
- Consumes: bütün komutlar (adlar, bayraklar, hata metinleri).

- [ ] **Step 1: Pencere kontrolü (elle, host projede)** — bir graph'ı Behavior penceresinde aç, `add_node` çalıştır, pencereye tıkla. Beklenen: pencere `VersionTimestamp` değişimini görüp yeniden yükler ve yeni node görünür. Sonra pencerede bir node taşı, kaydetme, `add_node` çalıştır → kaydedilmemiş-değişiklik hatası. İkisi de tutmazsa `GraphOps.Write` içinde, yazmadan önce açık bir `BehaviorWindow` bu asset'i gösteriyorsa (`Resources.FindObjectsOfTypeAll<EditorWindow>()`, tip adı `BehaviorWindow`) reddeden bir kontrol ekle, test et, commit'le.
- [ ] **Step 2: `SKILL.md` yaz** — frontmatter `name: behavior-bridge`, açıklama: Unity Behavior graph'larını okuma/düzenleme isteğinde kullan. Gövde: ön koşullar (`unity` CLI, editör açık, `unity command behavior status`), akış `list_node_types` → `read_graph` → düzenle → `read_graph` ile doğrula, komut tablosu, yeni node tipi gerekiyorsa `[NodeDescription]`'lı C# sınıfı yazıp `unity command script recompile`, hata metinleri ve anlamları.
- [ ] **Step 3: `plugin.json` yaz** — ad `mert-behavior-bridge`, skill yolu `Skills~/`; `claude plugin validate .` ile doğrula (alan adı farklıysa doğrulayıcının istediğini kullan).
- [ ] **Step 4: README** — ne yapar, kurulum (`unity` CLI beta notu, `unity pipeline install`, git URL satırı `https://github.com/MertKardas/behavior-bridge.git`), komut tablosu, test edilen sürümler, MIT, Unity paketlerinin Unity ToS altında olduğu notu.
- [ ] **Step 5: Uçtan uca** — host projede Claude'a skill üzerinden "Start altına Wait (2 sn) ve Log ekle" yaptır; `read_graph` çıktısı ve Play Mode'da graph'ın çalıştığını gör.
- [ ] **Step 6: Commit** — `docs: skill, plugin manifest, README; window behavior verified`.

### Task 9 (kullanıcı onayı gerekir): Git URL ile kurulum

- [ ] **Step 1:** Kullanıcıya sor: `MertKardas/behavior-bridge` reposu GitHub'da oluşturulup push edilsin mi? Onay yoksa burada dur.
- [ ] **Step 2:** Onaylanırsa push; host manifest'teki `file:` satırını git URL'siyle değiştir, Unity'nin paketi meta uyarısız içe aktardığını ve bütün testlerin PASS verdiğini doğrula; sonra `file:`'a geri dön.
- [ ] **Step 3:** `mert` marketplace'ine (`MertKardas/skills`) girdi ekleme — ayrı repo, ayrı onay.
