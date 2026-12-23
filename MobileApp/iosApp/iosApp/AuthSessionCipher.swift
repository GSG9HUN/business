import Foundation
import CryptoKit
import Security

final class NativeAuthSessionCipher {

    private enum Constants {
        static let service = "com.dc.melodiasmario.auth"
        static let account = "melodias_mario_auth_session_key"

        static let keySizeBytes = 32
        static let tagSizeBytes = 16
        static let nonceSizeBytes = 12
    }

    private struct EncryptedPayload: Codable {
        let iv: String
        let cipherText: String

        enum CodingKeys: String, CodingKey {
            case iv
            case cipherText = "cipher_text"
        }
    }

    private enum CipherError: Error {
        case invalidKey
        case missingKey
        case invalidPayload
        case keychainFailure(OSStatus)
    }

    private var keyQuery: [String: Any] {
        [
            kSecClass as String: kSecClassGenericPassword,
            kSecAttrService as String: Constants.service,
            kSecAttrAccount as String: Constants.account
        ]
    }

    func encrypt(plainText: String) throws -> String {
        let key = try getOrCreateSecretKey()

        let sealedBox = try AES.GCM.seal(
            Data(plainText.utf8),
            using: key
        )

        let iv = sealedBox.nonce.withUnsafeBytes { Data($0) }

        let encryptedData = sealedBox.ciphertext + sealedBox.tag

        let payload = EncryptedPayload(
            iv: iv.base64EncodedString(),
            cipherText: encryptedData.base64EncodedString()
        )

        let data = try JSONEncoder().encode(payload)

        return String(decoding: data, as: UTF8.self)
    }

    func decrypt(encryptedPayload: String) throws -> String {
        guard let key = try readSecretKey() else {
            throw CipherError.missingKey
        }

        let payload = try JSONDecoder().decode(
            EncryptedPayload.self,
            from: Data(encryptedPayload.utf8)
        )

        guard let iv = Data(base64Encoded: payload.iv),
              iv.count == Constants.nonceSizeBytes,

              let encryptedData = Data(base64Encoded: payload.cipherText),

              encryptedData.count >= Constants.tagSizeBytes
        else {
            throw CipherError.invalidPayload
        }

        let cipherText = encryptedData.dropLast(Constants.tagSizeBytes)

        let tag = encryptedData.suffix(Constants.tagSizeBytes)

        let nonce = try AES.GCM.Nonce(data: iv)

        let sealedBox = try AES.GCM.SealedBox(
            nonce: nonce,
            ciphertext: cipherText,
            tag: tag
        )

        let decryptedData = try AES.GCM.open(
            sealedBox,
            using: key
        )

        guard let plainText = String(
            data: decryptedData,
            encoding: .utf8
        ) else {
            throw CipherError.invalidPayload
        }

        return plainText
    }

    private func getOrCreateSecretKey() throws -> SymmetricKey {
        if let existingKey = try readSecretKey() {
            return existingKey
        }

        let key = SymmetricKey(size: .bits256)

        let keyData = key.withUnsafeBytes { Data($0) }

        var request = keyQuery

        request[kSecValueData as String] = keyData

        request[kSecAttrAccessible as String] = kSecAttrAccessibleWhenUnlockedThisDeviceOnly

        let status = SecItemAdd(request as CFDictionary, nil)

        if status == errSecDuplicateItem {
            guard let existingKey = try readSecretKey() else {
                throw CipherError.missingKey
            }

            return existingKey
        }

        guard status == errSecSuccess else {
            throw CipherError.keychainFailure(status)
        }

        return key
    }

    private func readSecretKey() throws -> SymmetricKey? {
        var request = keyQuery

        request[kSecReturnData as String] = true
        request[kSecMatchLimit as String] = kSecMatchLimitOne

        var result: CFTypeRef?

        let status = SecItemCopyMatching(
            request as CFDictionary,
            &result
        )

        if status == errSecItemNotFound {
            return nil
        }

        guard status == errSecSuccess else {
            throw CipherError.keychainFailure(status)
        }

        guard let data = result as? Data,
              data.count == Constants.keySizeBytes
        else {
            throw CipherError.invalidKey
        }

        return SymmetricKey(data: data)
    }
}