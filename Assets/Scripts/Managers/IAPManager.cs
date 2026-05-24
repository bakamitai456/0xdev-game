// IAPManager.cs
// In-App Purchase stub. Handles the 4 IAP products defined in the SRS.
//
// IMPORTANT: This file requires the Unity IAP package to be installed:
//   Window → Package Manager → In App Purchasing (com.unity.purchasing)
// After installation, remove the #if UNITY_IAP_STUB guards and implement
// IStoreListener fully.
//
// IAP Products:
//   ticket_pack_5:  5 tickets, $0.99
//   ticket_pack_15: 15 tickets, $2.99
//   ticket_pack_50: 50 tickets, $7.99
//   no_ads:         Remove ads, $1.99

using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OxDev
{
    /// <summary>
    /// Stub IAP manager. Replace with full Unity IAP IStoreListener implementation
    /// after installing the In App Purchasing package.
    /// </summary>
    public class IAPManager : MonoBehaviour
    {
        public static IAPManager Instance { get; private set; }

        // Product IDs
        public const string PRODUCT_TICKET_5   = "ticket_pack_5";
        public const string PRODUCT_TICKET_15  = "ticket_pack_15";
        public const string PRODUCT_TICKET_50  = "ticket_pack_50";
        public const string PRODUCT_NO_ADS     = "no_ads";

        // Display prices (shown before store initialises)
        private const string PRICE_TICKET_5    = "$0.99";
        private const string PRICE_TICKET_15   = "$2.99";
        private const string PRICE_TICKET_50   = "$7.99";
        private const string PRICE_NO_ADS      = "$1.99";

        // ---- Events ----
        public event System.Action<string> OnPurchaseSuccess; // productId
        public event System.Action<string> OnPurchaseFailed;  // reason

        private bool _isInitialized = false;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            InitializeIAP();
        }

        /// <summary>
        /// Initialize the Unity IAP system.
        /// STUB: Replace body with real Unity Purchasing.UnityPurchasing.Initialize() call.
        /// </summary>
        private void InitializeIAP()
        {
            // STUB – requires Unity IAP package.
            // Example real implementation:
            //
            //   var builder = ConfigurationBuilder.Instance(StandardPurchasingModule.Instance());
            //   builder.AddProduct(PRODUCT_TICKET_5,  ProductType.Consumable);
            //   builder.AddProduct(PRODUCT_TICKET_15, ProductType.Consumable);
            //   builder.AddProduct(PRODUCT_TICKET_50, ProductType.Consumable);
            //   builder.AddProduct(PRODUCT_NO_ADS,    ProductType.NonConsumable);
            //   UnityPurchasing.Initialize(this, builder);

            Debug.Log("[IAPManager] STUB: IAP not initialized. Install Unity IAP package.");
        }

        // ---- Public purchase API ----

        public void BuyTickets5()  => AttemptPurchase(PRODUCT_TICKET_5);
        public void BuyTickets15() => AttemptPurchase(PRODUCT_TICKET_15);
        public void BuyTickets50() => AttemptPurchase(PRODUCT_TICKET_50);
        public void BuyNoAds()     => AttemptPurchase(PRODUCT_NO_ADS);

        private void AttemptPurchase(string productId)
        {
            if (!_isInitialized)
            {
                Debug.LogWarning($"[IAPManager] STUB: IAP not initialised. Cannot buy {productId}.");
#if UNITY_EDITOR
                // Simulate purchase in editor for testing
                SimulatePurchase(productId);
#endif
                return;
            }

            // Real: _storeController.InitiatePurchase(productId);
            Debug.Log($"[IAPManager] STUB: Initiate purchase {productId}");
        }

#if UNITY_EDITOR
        private void SimulatePurchase(string productId)
        {
            Debug.Log($"[IAPManager] EDITOR: Simulating purchase of {productId}");
            ProcessPurchase(productId);
        }
#endif

        /// <summary>
        /// Called on successful purchase (real or simulated).
        /// </summary>
        private void ProcessPurchase(string productId)
        {
            switch (productId)
            {
                case PRODUCT_TICKET_5:
                    GachaManager.Instance?.AddTickets(5);
                    OnPurchaseSuccess?.Invoke(productId);
                    break;

                case PRODUCT_TICKET_15:
                    GachaManager.Instance?.AddTickets(15);
                    OnPurchaseSuccess?.Invoke(productId);
                    break;

                case PRODUCT_TICKET_50:
                    GachaManager.Instance?.AddTickets(50);
                    OnPurchaseSuccess?.Invoke(productId);
                    break;

                case PRODUCT_NO_ADS:
                    SaveManager.Instance.Current.noAdsPurchased = true;
                    SaveManager.Instance.Save();
                    OnPurchaseSuccess?.Invoke(productId);
                    break;

                default:
                    Debug.LogWarning($"[IAPManager] Unknown product: {productId}");
                    OnPurchaseFailed?.Invoke("Unknown product");
                    break;
            }
        }

        // ---- IStoreListener methods (stubbed; uncomment after installing Unity IAP) ----

        // public void OnInitialized(IStoreController controller, IExtensionProvider extensions)
        // {
        //     _storeController = controller;
        //     _isInitialized   = true;
        //     Debug.Log("[IAPManager] IAP initialized.");
        // }

        // public void OnInitializeFailed(InitializationFailureReason error)
        // {
        //     Debug.LogError($"[IAPManager] IAP init failed: {error}");
        // }

        // public PurchaseProcessingResult ProcessPurchase(PurchaseEventArgs args)
        // {
        //     ProcessPurchase(args.purchasedProduct.definition.id);
        //     return PurchaseProcessingResult.Complete;
        // }

        // public void OnPurchaseFailed(Product product, PurchaseFailureReason failureReason)
        // {
        //     OnPurchaseFailed?.Invoke(failureReason.ToString());
        // }

        // ---- Price display helpers ----

        public string GetPrice(string productId)
        {
            // With real IAP: return _storeController.products.WithID(productId).metadata.localizedPriceString;
            switch (productId)
            {
                case PRODUCT_TICKET_5:  return PRICE_TICKET_5;
                case PRODUCT_TICKET_15: return PRICE_TICKET_15;
                case PRODUCT_TICKET_50: return PRICE_TICKET_50;
                case PRODUCT_NO_ADS:    return PRICE_NO_ADS;
                default:                return "N/A";
            }
        }
    }
}
