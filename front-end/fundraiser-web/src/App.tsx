import { Routes, Route, Navigate } from 'react-router-dom';
import { Layout } from './components/Layout';
import { useAuth } from './context/useAuth';
import { HomePage } from './pages/HomePage';
import { LoginPage } from './pages/LoginPage';
import { CreateCampaignPage } from './pages/CreateCampaignPage';
import { CampaignPage } from './pages/CampaignPage';
import { ComingSoonPage } from './pages/ComingSoonPage';

function ProtectedRoute({ children }: { children: React.ReactNode }) {
  const { isAuthenticated } = useAuth();
  return isAuthenticated ? <>{children}</> : <Navigate to="/login" replace />;
}

export default function App() {
  return (
    // Layout = the FundFriends frame (green page, rounded sheet, header, pink rule, footer).
    <Layout>
      <Routes>
        <Route path="/" element={<HomePage />} />
        {/* /browse reuses the list page for now (with ?search= filtering). It gets its own
            Figma layout in the browse PR. */}
        <Route path="/browse" element={<HomePage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/campaigns/:id" element={<CampaignPage />} />
        <Route
          path="/campaigns/new"
          element={
            <ProtectedRoute>
              <CreateCampaignPage />
            </ProtectedRoute>
          }
        />
        <Route path="/about" element={<ComingSoonPage title="About FundFriends" />} />
        <Route path="/contact" element={<ComingSoonPage title="Contact" />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </Layout>
  );
}
