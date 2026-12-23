import Foundation
import Security
import Shared

final class KeychainStorage: NSObject, IosKeychain {

    private let cipher = NativeAuthSessionCipher()

    private enum Constants {
        static let service = "com.dc.melodiasmario.auth"
        static let account = "authenticated_session"
    }

    private var query: [String: Any] {
        [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: Constants.service,
            kSecAttrAccount as String: Constants.account
        ]
    }

    func read() -> KeychainReadResult {
        var request = query

        request[kSecReturnData as String] = true
        request[kSecMatchLimit as String] = kSecMatchLimitOne

        var result: CFTypeRef?

        let status = SecItemCopyMatching(
            request as CFDictionary,
            &result
        )

        if status == errSecItemNotFound {
            return KeychainReadResult(value: nil, status: errSecSuccess)
        }

        guard status == errSecSuccess else {
            return KeychainReadResult(value: nil, status: status)
        }

        guard let data = result as? Data,
              let value = String(
                  data: data,
                  encoding: .utf8
              )
        else {
            return KeychainReadResult(value: nil, status: errSecDecode)
        }

        return KeychainReadResult(value: value, status: errSecSuccess)
    }

    func write(value: String) -> Int32 {
        let data = Data(value.utf8)

        let attributes: [String: Any] = [
            kSecValueData as String: data,
            kSecAttrAccessible as String: kSecAttrAccessibleWhenUnlockedThisDeviceOnly
        ]

        let updateStatus = SecItemUpdate(
            query as CFDictionary,
            attributes as CFDictionary
        )

        if updateStatus != errSecItemNotFound {
            return updateStatus
        }

        var item = query

        attributes.forEach { key, value in item[key] = value }

        let insertStatus = SecItemAdd(
            item as CFDictionary,
            nil
        )

        if insertStatus == errSecDuplicateItem {
            return SecItemUpdate(
                query as CFDictionary,
                attributes as CFDictionary
            )
        }

        return insertStatus
    }

    func delete() -> Int32 {
        let status = SecItemDelete(query as CFDictionary)

        if status == errSecItemNotFound {
            return errSecSuccess
        }

        return status
    }

    func encrypt(plainText: String) -> String? {
        return try? cipher.encrypt(plainText: plainText)
    }

    func decrypt(encryptedPayload: String) -> String? {
        return try? cipher.decrypt(encryptedPayload: encryptedPayload)
    }
}