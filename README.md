# NFCReaderUnity

A simple Unity project for reading **NFC Tag IDs** on Android devices.  
Created using **Unity 6000.0.058f2**.

Currently, the project supports **basic NFC tag detection only**.

---

## Features
-  Checks if NFC is supported and enabled  
-  Reads and displays Tag ID (UID)  
-  Logs NFC data through **Android Logcat**  
-  Works only on **real Android devices**  
-  NDEF message reading and other advanced NFC features are **not implemented yet**


##  How to Test
1. Build and install the project on an Android device.  
2. Enable **NFC** in the device settings.  
3. Tap an NFC tag on the phone.  
4. The app will display the Tag ID Only: XXXXXXXX

## Debugging 
- Use Android Logcat to view NFC logs 
- **Unity → Window → Analysis → Android Logcat**
- Look for logs such as: **Tag ID Only**

### Notes Works only on Android devices, not in the Unity Editor. Only Tag ID reading is functional at this stage.