import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { Layout } from './components/Layout'
import { RequireAuth } from './components/RequireAuth'
import { RequireRole } from './components/RequireRole'
import { AuthProvider } from './context/AuthProvider'
import { DictionariesPage } from './pages/DictionariesPage'
import { LoginPage } from './pages/LoginPage'
import { ReportPage } from './pages/ReportPage'
import { TicketDetailsPage } from './pages/TicketDetailsPage'
import { TicketFormPage } from './pages/TicketFormPage'
import { TicketListPage } from './pages/TicketListPage'

function App() {
  return (
    <BrowserRouter>
      <AuthProvider>
        <Routes>
          <Route path="login" element={<LoginPage />} />
          <Route
            element={
              <RequireAuth>
                <Layout />
              </RequireAuth>
            }
          >
            <Route index element={<Navigate to="/tickets" replace />} />
            <Route path="tickets" element={<TicketListPage />} />
            <Route
              path="tickets/new"
              element={
                <RequireRole roles={['Resident', 'Admin']}>
                  <TicketFormPage />
                </RequireRole>
              }
            />
            <Route path="tickets/:id" element={<TicketDetailsPage />} />
            <Route
              path="tickets/:id/edit"
              element={
                <RequireRole roles={['Resident', 'Admin']}>
                  <TicketFormPage />
                </RequireRole>
              }
            />
            <Route
              path="report"
              element={
                <RequireRole roles={['Admin']}>
                  <ReportPage />
                </RequireRole>
              }
            />
            <Route
              path="dictionaries"
              element={
                <RequireRole roles={['Admin']}>
                  <DictionariesPage />
                </RequireRole>
              }
            />
            <Route path="*" element={<p className="empty">Nie znaleziono strony.</p>} />
          </Route>
        </Routes>
      </AuthProvider>
    </BrowserRouter>
  )
}

export default App
