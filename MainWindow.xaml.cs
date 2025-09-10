using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace MiniBrowser
{
    public partial class MainWindow : Window
    {
        private const string HomeUrl = "https://www.bing.com";

        public MainWindow() => InitializeComponent();

        private async void Window_Loaded(object sender, RoutedEventArgs e)
        {
            await EnsureInitFor(GetActiveWebView());
            Navigate(HomeUrl);
        }

        private WebView2 GetActiveWebView()
        {
            if (Tabs.SelectedContent is Grid grid)
                return grid.Children.OfType<WebView2>().First();
            return Browser;
        }

        private async System.Threading.Tasks.Task EnsureInitFor(WebView2 webView)
        {
            if (webView.CoreWebView2 is null)
            {
                await webView.EnsureCoreWebView2Async();
                webView.CoreWebView2.NewWindowRequested += (s, e) =>
                {
                    e.Handled = true;
                    var url = e.Uri;
                    AddTab(url);
                };
                webView.CoreWebView2.DownloadStarting += (s, e) =>
                {
                    e.ResultFilePath = e.ResultFilePath;
                    StatusText.Text = $"Downloading: {System.IO.Path.GetFileName(e.ResultFilePath)}";
                };
                webView.CoreWebView2.HistoryChanged += (s, e) =>
                {
                    AddressBar.Text = webView.Source?.ToString() ?? "";
                };
            }
        }

        private async void Navigate(string urlOrQuery)
        {
            var webView = GetActiveWebView();
            await EnsureInitFor(webView);

            if (!Uri.TryCreate(urlOrQuery, UriKind.Absolute, out var uri))
                uri = new Uri($"https://www.bing.com/search?q={Uri.EscapeDataString(urlOrQuery)}");

            webView.Source = uri;
            AddressBar.Text = uri.ToString();
            StatusText.Text = "Loading...";
        }

        private void SyncTitleToTab(WebView2 webView, string fallback = "New Tab")
        {
            var tab = Tabs.SelectedItem as TabItem;
            tab!.Header = string.IsNullOrWhiteSpace(webView.CoreWebView2?.DocumentTitle) ? fallback : webView.CoreWebView2.DocumentTitle;
        }

        private async void AddTab(string? startUrl = null)
        {
            var tab = new TabItem { Header = "New Tab" };
            var grid = new Grid();

            var view = new WebView2
            {
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch
            };

            view.NavigationCompleted += Browser_NavigationCompleted;
            grid.Children.Add(view);
            tab.Content = grid;

            Tabs.Items.Add(tab);
            Tabs.SelectedItem = tab;

            await EnsureInitFor(view);
            Navigate(string.IsNullOrWhiteSpace(startUrl) ? HomeUrl : startUrl);
        }


        private void Go_Click(object sender, RoutedEventArgs e) => Navigate(AddressBar.Text);
        private void AddressBar_KeyDown(object sender, KeyEventArgs e) { if (e.Key == Key.Enter) Navigate(AddressBar.Text); }
        private void Back_Click(object sender, RoutedEventArgs e) { var w = GetActiveWebView(); if (w.CoreWebView2?.CanGoBack == true) w.CoreWebView2.GoBack(); }
        private void Forward_Click(object sender, RoutedEventArgs e) { var w = GetActiveWebView(); if (w.CoreWebView2?.CanGoForward == true) w.CoreWebView2.GoForward(); }
        private void Reload_Click(object sender, RoutedEventArgs e) => GetActiveWebView().Reload();
        private void Home_Click(object sender, RoutedEventArgs e) => Navigate(HomeUrl);
        private void NewTab_Click(object sender, RoutedEventArgs e) => AddTab();
        private void CloseTab_Click(object sender, RoutedEventArgs e)
        {
            if (Tabs.Items.Count <= 1) return;
            var idx = Tabs.SelectedIndex;
            Tabs.Items.RemoveAt(idx);
            Tabs.SelectedIndex = Math.Max(0, idx - 1);
        }

        private void Tabs_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            var wv = GetActiveWebView();
            if (wv?.Source != null) AddressBar.Text = wv.Source.ToString();
        }

        private void Browser_NavigationCompleted(object? sender, CoreWebView2NavigationCompletedEventArgs e)
        {
            var wv = GetActiveWebView();
            StatusText.Text = e.IsSuccess ? "Done" : $"Error: {e.WebErrorStatus}";
            if (wv?.CoreWebView2 != null) SyncTitleToTab(wv);
        }
    }
}
