create table if not exists Cryptocurrencies
(
    Id int primary key generated always as identity,
    Symbol varchar(20) not null UNIQUE
);

CREATE TABLE IF NOT EXISTS CryptocurrencyPrices (
    CryptocurrencyId int,
    Timestamp TIMESTAMP WITH TIME ZONE NOT NULL,
    Open NUMERIC(20, 8),
    High NUMERIC(20, 8),
    Low NUMERIC(20, 8),
    Close NUMERIC(20, 8),
    Volume NUMERIC(40, 8),
    QuoteVolume NUMERIC(40, 8),
    NumberTrades INTEGER,
    Range NUMERIC(20, 8),
    Change NUMERIC(20, 8),
    PRIMARY KEY (CryptocurrencyId, Timestamp),
    constraint FK_Prices_Cryptocurrencies foreign key (CryptocurrencyId) references CryptoCurrencies(Id)
);
