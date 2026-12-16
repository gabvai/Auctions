import { Route, Routes } from 'react-router'
import RequireAuth from './auth/RequireAuth'
import { ROLES } from './auth/roles'
import Layout from './components/Layout'
import AuctionsPage from './pages/AuctionsPage'
import AuthPage from './pages/AuthPage'
import AuctionDetailsPage from './pages/AuctionDetailsPage'
import AuctionFormPage from './pages/AuctionFormPage'
import CategoriesAdminPage from './pages/CategoriesAdminPage'
import NotFoundPage from './pages/NotFoundPage'

/**
 * Maršrutai pagal wireframe'us (docs/wireframes).
 * 05 statymo patvirtinimo modalas atskiro maršruto neturi – jis atidaromas aukciono detalių lange.
 */
export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<AuctionsPage />} />
        <Route path="prisijungti" element={<AuthPage />} />
        <Route path="aukcionai/naujas" element={<RequireAuth><AuctionFormPage /></RequireAuth>} />
        <Route path="aukcionai/:categoryId/:auctionId" element={<AuctionDetailsPage />} />
        <Route path="aukcionai/:categoryId/:auctionId/redaguoti" element={<RequireAuth><AuctionFormPage /></RequireAuth>} />
        <Route path="admin/kategorijos" element={<RequireAuth role={ROLES.admin}><CategoriesAdminPage /></RequireAuth>} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
    </Routes>
  )
}
