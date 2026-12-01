using System;
using UnityEngine;
using UnityEngine.UIElements;

public class AppStoreWindow : DesktopToolkitWindow
{
    [Serializable]
    private class Product
    {
        public GameObject shortcut;
        public int price;
        public string category, description;
    }

    [SerializeField] private Product[] products;
    private string filter = "All";
    private string featured;
    private bool russian;

    internal void ShowProduct(string product)
    {
        featured = product;
        Refresh();
    }

    private void Update()
    {
        if (russian != GameText.Russian) Refresh();
    }

    public override void Setup(DesktopManager owner, WindowData data)
    {
        Open(owner, "RetroMail/AppStore", "Software Store", 2f / 3f);
        foreach (string tab in new[] { "All", "Security", "Utilities", "Purchased" })
        {
            var button = new Button(() => { filter = tab; featured = null; Refresh(); }) { text = GameText.Get(tab), userData = tab };
            window.Q("tabs").Add(button);
        }
        owner.BalanceChanged += Refresh;
        owner.IconsChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        russian = GameText.Russian;
        window.Q<Label>("balance").text = GameText.Format("{0:N0} ₽", desktop.Balance);
        foreach (Button tab in window.Q("tabs").Children())
        {
            tab.text = GameText.Get((string)tab.userData);
            tab.EnableInClassList("selected", featured == null && Equals(tab.userData, filter));
        }
        var catalog = window.Q<ScrollView>("catalog");
        catalog.Clear();
        foreach (var product in products)
        {
            bool installed = desktop.IsInstalled(product.shortcut);
            if (featured != null ? product.shortcut.name != featured :
                filter != "All" && filter != product.category && !(filter == "Purchased" && installed)) continue;
            var row = new VisualElement { userData = product.shortcut.name };
            row.AddToClassList("product");
            var icon = new Image { sprite = product.shortcut.GetComponent<UnityEngine.UI.Image>().sprite };
            icon.AddToClassList("store-icon");
            row.Add(icon);
            var info = new VisualElement();
            info.AddToClassList("info");
            var nameLabel = new Label(GameText.Get(product.shortcut.name));
            nameLabel.AddToClassList("product-name");
            info.Add(nameLabel);
            info.Add(new Label(GameText.Get(product.description)));
            row.Add(info);
            var price = new Label(product.price == 0 ? GameText.Get("Free") : GameText.Format("{0:N0} ₽", product.price));
            price.AddToClassList("price");
            row.Add(price);
            var action = new Button(() => desktop.TryInstall(product.shortcut, product.price));
            action.text = installed ? GameText.Get("Installed") : product.price == 0 ? GameText.Get("Install") : GameText.Get("Buy...");
            action.AddToClassList("action");
            action.SetEnabled(!installed && desktop.Balance >= product.price);
            row.Add(action);
            catalog.Add(row);
        }
        window.Q<Label>("count").text = GameText.Format("{0} application(s) available.", catalog.childCount);
    }

    protected override void OnDestroy()
    {
        if (desktop)
        {
            desktop.BalanceChanged -= Refresh;
            desktop.IconsChanged -= Refresh;
        }
        base.OnDestroy();
    }
}