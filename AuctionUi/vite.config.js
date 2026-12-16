import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// API adresas kūrimo metu (AuctionApi paleidžiamas su "dotnet run")
const API_URL = 'http://localhost:5223'

export default defineConfig({
  plugins: [react()],
  server: {
    // Užklausos į /api (ir Swagger) persiunčiamos į API – naršyklei tai tas pats adresas, todėl CORS nereikia
    proxy: {
      '/api': API_URL,
      '/swagger': API_URL,
      '/openapi': API_URL,
    },
  },
})
