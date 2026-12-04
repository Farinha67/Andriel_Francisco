using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;

public static class GameEconomy
{
    private const string BalanceKey = "Carta.PlayerBalance.v1";
    private static int balance;
    private static bool initialized;
    public static int Balance
    {
        get
        {
            return initialized ? balance : PlayerPrefs.GetInt(BalanceKey, 0);
        }
    }
    public static void StartNewGame(int startingBalance)
    {
        balance = Mathf.Max(0, startingBalance);
        initialized = true;
        PlayerPrefs.SetInt(BalanceKey, balance);
        PlayerPrefs.Save();
    }

    public static void EnsureInitialized(int startingBalance)
    {
        if (initialized) return;
        balance = PlayerPrefs.GetInt(BalanceKey, Mathf.Max(0, startingBalance));
        initialized = true;
        PlayerPrefs.SetInt(BalanceKey, balance);
        PlayerPrefs.Save();
    }
    public static void AddMoney(int amount)
    {
        EnsureInitialized(0);
        if (amount <= 0) return;
        balance = Mathf.Max(0, balance + amount);
        PlayerPrefs.SetInt(BalanceKey, balance);
        PlayerPrefs.Save();
    }

    public static bool TrySpendMoney(int amount)
    {
        EnsureInitialized(0);
        if (amount <= 0 || balance < amount) return false;
        balance -= amount;
        PlayerPrefs.SetInt(BalanceKey, balance);
        PlayerPrefs.Save();
        return true;
    }
}

public class InventoryManager : MonoBehaviour
{
    private static InventoryManager instance;

    [System.Serializable]
    public class ItemStack
    {
        public ItemData item;
        public int quantidade;
        public ItemStack(ItemData item, int quantidade) { this.item = item; this.quantidade = quantidade; }
    }

    [Header("Optional legacy UI")]
    [SerializeField] private TMP_Text inventarioTexto;
    [SerializeField] private TMP_Text dinheiroTexto;
    [Header("Starting money")]
    [SerializeField, Min(0)] private int dinheiroInicial = 0;
    [SerializeField] private AudioClip efeitoVenda;
    private readonly List<ItemStack> itens = new List<ItemStack>();
    private AudioSource audioEfeitos;
    public int Dinheiro { get { return GameEconomy.Balance; } }

    public static void StartNewGame(int startingBalance = 0)
    {
        GameEconomy.StartNewGame(startingBalance);
        if (instance == null) return;
        instance.itens.Clear();
        instance.AtualizarInterface();
        instance.AtualizarStatusHUD();
    }
    public int TotalItens
    {
        get { int total = 0; for (int i = 0; i < itens.Count; i++) total += itens[i].quantidade; return total; }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
        audioEfeitos = GetComponent<AudioSource>();
        if (audioEfeitos == null) audioEfeitos = gameObject.AddComponent<AudioSource>();
        audioEfeitos.playOnAwake = false;
        audioEfeitos.spatialBlend = 0f;
        GameEconomy.EnsureInitialized(dinheiroInicial);
        AtualizarInterface();
        AtualizarStatusHUD();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    public void AdicionarItem(ItemData item)
    {
        if (item == null) return;
        ItemStack stack = itens.Find(x => x.item == item);
        if (stack != null) stack.quantidade++;
        else itens.Add(new ItemStack(item, 1));
        AtualizarInterface();
        AtualizarStatusHUD();
    }

    public int CalcularValorTotal()
    {
        int total = 0;
        foreach (ItemStack stack in itens)
            if (stack.item != null) total += Mathf.Max(0, stack.item.pre\u00E7oVenda) * stack.quantidade;
        return total;
    }

    public string GetResumoInventario()
    {
        if (itens.Count == 0) return "Sua sacola está vazia.";
        StringBuilder texto = new StringBuilder();
        foreach (ItemStack stack in itens)
        {
            if (stack.item == null || stack.quantidade <= 0) continue;
            int valor = Mathf.Max(0, stack.item.pre\u00E7oVenda) * stack.quantidade;
            texto.Append("- ").Append(stack.item.nomeItem).Append("  x ").Append(stack.quantidade)
                .Append("     R$ ").Append(valor.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"))).AppendLine();
        }
        return texto.ToString().TrimEnd();
    }

    public void VenderTudo()
    {
        int total = CalcularValorTotal();
        if (total <= 0) { GameHUD.ShowToast("Sua sacola está vazia."); return; }
        if (efeitoVenda != null && audioEfeitos != null)
            audioEfeitos.PlayOneShot(efeitoVenda, 0.8f);
        GameEconomy.AddMoney(total);
        itens.Clear();
        AtualizarInterface();
        AtualizarStatusHUD();
        GameHUD.ShowToast("Você recebeu R$ " + total.ToString("N0", CultureInfo.GetCultureInfo("pt-BR")) + " pela venda.", 2.6f);
    }

    private void AtualizarStatusHUD() { GameHUD.SetCollectionStatus(TotalItens, CalcularValorTotal()); }

    public void AtualizarInterface()
    {
        if (inventarioTexto != null) inventarioTexto.text = itens.Count == 0 ? "Sacola\nVazia" : "Sacola\n" + GetResumoInventario();
        if (dinheiroTexto != null) dinheiroTexto.text = "R$ " + Dinheiro.ToString("N0", CultureInfo.GetCultureInfo("pt-BR"));
    }
}
