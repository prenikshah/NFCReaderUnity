using UnityEngine;
using TMPro;
using System.Text;
using System;


#if UNITY_ANDROID && !UNITY_EDITOR
using UnityEngine.Android;
#endif

public class NFCReader : MonoBehaviour
{
    public TextMeshProUGUI nfcText;

#if UNITY_ANDROID && !UNITY_EDITOR
    AndroidJavaObject activity;
    AndroidJavaObject nfcAdapter;
#endif

    void Start()
    {  
#if UNITY_ANDROID && !UNITY_EDITOR
        activity = new AndroidJavaClass("com.unity3d.player.UnityPlayer")
            .GetStatic<AndroidJavaObject>("currentActivity");

        nfcAdapter = new AndroidJavaClass("android.nfc.NfcAdapter")
            .CallStatic<AndroidJavaObject>("getDefaultAdapter", activity);

        if (nfcAdapter == null)
            UpdateText("NFC not supported on this device");
        else if (!nfcAdapter.Call<bool>("isEnabled"))
            UpdateText("NFC is disabled — enable it in settings");
        else
            UpdateText("Ready — tap an NFC tag");
#endif
    }
    /// <summary>
    /// Enable and Disable Foreground Dispatch
    /// </summary>
    /// <param name="hasFocus"></param>
    #if UNITY_ANDROID && !UNITY_EDITOR
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus)
            EnableForegroundDispatch();
        else
            DisableForegroundDispatch();
    }

    private void EnableForegroundDispatch()
    {
        var intent = new AndroidJavaObject("android.content.Intent", activity, activity.GetRawClass());
        intent.Call<AndroidJavaObject>("addFlags", 0x20000000); // FLAG_ACTIVITY_SINGLE_TOP

        AndroidJavaObject pendingIntent = new AndroidJavaClass("android.app.PendingIntent")
            .CallStatic<AndroidJavaObject>("getActivity", activity, 0, intent, 0x04000000); // FLAG_IMMUTABLE

        nfcAdapter.Call("enableForegroundDispatch", activity, pendingIntent, null, null);
    }

    private void DisableForegroundDispatch()
    {
        nfcAdapter.Call("disableForegroundDispatch", activity);
    }

    private void Update()
    {
        // Check new intent each frame
        AndroidJavaObject intent = activity.Call<AndroidJavaObject>("getIntent");
        if (intent != null)
        {
            string action = intent.Call<string>("getAction");
            if (action == "android.nfc.action.TAG_DISCOVERED")
            {
                HandleNfcIntent(intent);

                AndroidJavaObject nullIntent = new AndroidJavaObject("android.content.Intent");
                activity.Call("setIntent", nullIntent);
            }
        }
    }
    /// <summary>
    /// Handles NFC tag events triggered by an Android intent.
    /// TODO: Add support for reading and parsing NDEF messages.
    /// </summary>
    /// <param name="intent"></param>
    private void HandleNfcIntent(AndroidJavaObject intent)
    {
        Debug.Log("NFC Intent received");
        var rawMsgs = intent.Call<AndroidJavaObject[]>("getParcelableArrayExtra", "android.nfc.extra.NDEF_MESSAGES");
        var tag1 = intent.Call<AndroidJavaObject>("getParcelableExtra", "android.nfc.extra.TAG");
        string[] techList = tag1.Call<string[]>("getTechList");
        foreach (string tech in techList)
        {
            string respHex = HandleIsoDep(tag1);
            Debug.Log("APDU reply: " + respHex);
        }
        if (rawMsgs != null && rawMsgs.Length > 0)
        {
            var ndefMsg = rawMsgs[0];
            var records = ndefMsg.Call<AndroidJavaObject[]>("getRecords");

            foreach (var record in records)
            {
                byte[] payload = record.Call<byte[]>("getPayload");
                string type = record.Call<string>("getType");

                if (payload != null && payload.Length > 0)
                {
                    byte languageCodeLength = payload[0];
                    string text;

                    if (payload.Length > languageCodeLength + 1)
                        text = Encoding.UTF8.GetString(payload, languageCodeLength + 1, payload.Length - languageCodeLength - 1);
                    else
                        text = Encoding.UTF8.GetString(payload);

                    UpdateText($"NDEF Record ({type}): {text}");
                    Debug.Log($"NDEF Record ({type}): {text}");
                }
            }
        }
        else
        {
            var tag = intent.Call<AndroidJavaObject>("getParcelableExtra", "android.nfc.extra.TAG");
            var id = tag.Call<byte[]>("getId");
            string hex = BitConverter.ToString(id).Replace("-", "");
            UpdateText("Tag ID Only: " + hex);
            Debug.Log("Tag ID Only: " + hex);
        }
    }
    /// <summary>
    /// Connects to an NFC tag using the IsoDep (ISO-DEP / ISO 14443-4) protocol, sends example APDU commands, logs their responses, and returns the decoded data.
    /// </summary>
    /// <param name="tag"></param>
    /// <returns></returns>
    private string HandleIsoDep(AndroidJavaObject tag)
    {
        #if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            var isoDepClass = new AndroidJavaClass("android.nfc.tech.IsoDep");
            AndroidJavaObject iso = isoDepClass.CallStatic<AndroidJavaObject>("get", tag);
            if (iso == null)
            {
                Debug.Log("IsoDep not available on this tag.");
                return null;
            }

            iso.Call("connect");
            Debug.Log("IsoDep Connected.");

            // Example APDU 1: SELECT Master File (3F00)
            byte[] selectMF = HexStringToBytes("00A4000C023F00");
            byte[] resp = iso.Call<byte[]>("transceive", selectMF);
            Debug.Log("SELECT MF -> " + BytesToHex(resp));

            // Example APDU 2: Try SELECT Dedicated File (E103)
            byte[] selectFile = HexStringToBytes("00A4000C02E103");
            resp = iso.Call<byte[]>("transceive", selectFile);
            Debug.Log("SELECT DF E103 -> " + BytesToHex(resp));

            // Example APDU 3: Read Binary
            byte[] read = HexStringToBytes("00B000000F");
            resp = iso.Call<byte[]>("transceive", read);
            Debug.Log("READ 00B000000F -> " + BytesToHex(resp));

            iso.Call("close");

            if (resp != null && resp.Length > 2)
            {
                string text = Encoding.UTF8.GetString(resp);
                Debug.Log("Decoded: " + text);
                return text;
            }

            return "No response data.";
        }
        catch (Exception e)
        {
            Debug.LogError("IsoDep error: " + e);
            return null;
        }
#else
        Debug.LogWarning("IsoDep only works on Android device.");
        return null;
#endif
    }
    /// <summary>
    /// Converts a hexadecimal string into a byte array. Removes any spaces and parses each pair of hex characters as a byte.
    /// </summary>
    /// <param name="hex">The hexadecimal string (with or without spaces).</param>
    /// <returns>A byte array representing the parsed hex values.</returns>
    private static byte[] HexStringToBytes(string hex)
    {
        hex = hex.Replace(" ", "");
        int len = hex.Length / 2;
        byte[] result = new byte[len];
        for (int i = 0; i < len; i++)
            result[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
        return result;
    }
    /// <summary>
    /// Converts a byte array into a continuous uppercase hexadecimal string (e.g., "01A3FF") without separators.
    /// </summary>
    /// <param name="bytes">The byte array to convert.</param>
    /// <returns>A hex string representation, or an empty string if null.</returns>
    private static string BytesToHex(byte[] bytes)
    {
        if (bytes == null) return "";
        return BitConverter.ToString(bytes).Replace("-", "");
    }
    /// <summary>
    /// Parses a raw NDEF message byte array and extracts supported record types. Currently supports Text (T) and URI (U) records, returning a readable description.
    /// </summary>
    /// <param name="data">The raw NDEF message bytes.</param>
    /// <returns>A formatted string describing the parsed NDEF record, including text or URI content, "(Invalid NDEF)" for insufficient data, or "(parse error)" if an exception occurs.</returns>
    private string ParseNdefMessage(byte[] data)
    {
        try
        {
            if (data.Length < 3) return "(Invalid NDEF)";

            int index = 0;
            byte header = data[index++];
            bool me = (header & 0x40) != 0; // Message End
            bool sr = (header & 0x10) != 0; // Short Record

            byte typeLength = data[index++];
            int payloadLength = sr ? data[index++] : (data[index++] << 24 | data[index++] << 16 | data[index++] << 8 | data[index++]);

            byte type = data[index++];
            string recordType = ((char)type).ToString();

            if (recordType == "T") // Text
            {
                int langLen = data[index++] & 0x3F;
                string lang = Encoding.ASCII.GetString(data, index, langLen);
                index += langLen;

                string text = Encoding.UTF8.GetString(data, index, payloadLength - 1 - langLen);
                return $"Text ({lang}): {text}";
            }
            else if (recordType == "U") // URI
            {
                byte uriId = data[index++];
                string uri = Encoding.UTF8.GetString(data, index, payloadLength - 1);
                return $"URI: {uri}";
            }
            else
            {
                return $"Unknown NDEF Record: {recordType}";
            }
        }
        catch (Exception e)
        {
            Debug.LogError("NDEF parse error: " + e);
            return "(parse error)";
        }
    }

#endif
    
    public void UpdateText(string msg)
    {
        Debug.Log(msg);
        if (nfcText != null)
            nfcText.text = msg;
    }
}
