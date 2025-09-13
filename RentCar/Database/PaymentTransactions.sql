-- PaymentTransactions tablosu oluştur
CREATE TABLE IF NOT EXISTS PaymentTransactions (
    Id INT AUTO_INCREMENT PRIMARY KEY,
    ReservationId INT NOT NULL,
    Provider VARCHAR(50) NOT NULL, -- 'test', 'iyzico', etc.
    ConversationId VARCHAR(100) NOT NULL UNIQUE,
    Token VARCHAR(255) NULL,
    PaymentId VARCHAR(100) NULL,
    Status VARCHAR(50) NOT NULL, -- 'Init', 'Success', 'Failure', 'Pending'
    RawResponse TEXT NULL,
    CreatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP,
    UpdatedAt TIMESTAMP DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    
    INDEX idx_reservation (ReservationId),
    INDEX idx_conversation (ConversationId),
    INDEX idx_status (Status),
    INDEX idx_created (CreatedAt)
);

-- Örnek veri ekle (test için)
INSERT INTO PaymentTransactions (ReservationId, Provider, ConversationId, Status, RawResponse) 
VALUES (1, 'test', 'test_conv_1', 'Success', 'Test payment successful')
ON DUPLICATE KEY UPDATE Status = VALUES(Status);
