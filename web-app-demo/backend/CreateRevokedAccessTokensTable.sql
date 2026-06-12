-- Create RevokedAccessTokens table
CREATE TABLE [RevokedAccessTokens] (
    [Id] UNIQUEIDENTIFIER NOT NULL,
    [Token] NVARCHAR(2000) NOT NULL,
    [UserId] UNIQUEIDENTIFIER NOT NULL,
    [RevokedAt] DATETIME2 NOT NULL,
    [ExpiresAt] DATETIME2 NOT NULL,
    CONSTRAINT [PK_RevokedAccessTokens] PRIMARY KEY ([Id])
);

-- Create indexes
CREATE INDEX [IX_RevokedAccessTokens_Token] ON [RevokedAccessTokens]([Token]);
CREATE INDEX [IX_RevokedAccessTokens_UserId] ON [RevokedAccessTokens]([UserId]);

-- Add foreign key constraint
ALTER TABLE [RevokedAccessTokens]
ADD CONSTRAINT [FK_RevokedAccessTokens_Users_UserId] 
FOREIGN KEY ([UserId]) 
REFERENCES [Users]([Id]) ON DELETE CASCADE;
