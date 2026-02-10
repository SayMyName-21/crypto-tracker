from pydantic_settings import BaseSettings
from typing import Optional
import os

class Settings(BaseSettings):
    # template
    db_host: str = os.getenv("DB_HOST", "postgres")
    db_port: int = int(os.getenv("DB_PORT", "5432"))
    db_name: str = os.getenv("DB_NAME", "crypto_data")
    db_user: str = os.getenv("DB_USER", "postgres")
    db_password: str = os.getenv("DB_PASSWORD", "postgres")
    
    exchange_id: str = "binance"
    api_key: Optional[str] = None
    api_secret: Optional[str] = None
    
    max_symbols: int = 1000
    max_workers: int = 16
    batch_size: int = 30
    
    max_retries: int = 3
    retry_delay: float = 1.0
    
    request_delay: float = 0.1
    
    class Config:
        env_file = ".env"
        case_sensitive = False

settings = Settings()
