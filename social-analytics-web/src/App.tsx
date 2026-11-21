import { BrowserRouter, Navigate, Route, Routes } from "react-router-dom";
import { AuthProvider, useAuth } from "./auth/AuthContext";
import Layout from "./components/Layout";
import { Loading } from "./components/ui";
import ComparePage from "./pages/ComparePage";
import CustomerPage from "./pages/CustomerPage";
import LoginPage from "./pages/LoginPage";
import OverviewPage from "./pages/OverviewPage";
import PostsPage from "./pages/PostsPage";
import UploadPage from "./pages/UploadPage";
import { ThemeProvider } from "./theme/ThemeContext";

function Gate() {
  const { status } = useAuth();

  if (status === "loading") {
    return <Loading />;
  }

  if (status === "anonymous") {
    return <LoginPage />;
  }

  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<OverviewPage />} />
        <Route path="customers/:clientId" element={<CustomerPage />} />
        <Route path="compare" element={<ComparePage />} />
        <Route path="posts" element={<PostsPage />} />
        <Route path="upload" element={<UploadPage />} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Route>
    </Routes>
  );
}

export default function App() {
  return (
    <ThemeProvider>
      <BrowserRouter>
        <AuthProvider>
          <Gate />
        </AuthProvider>
      </BrowserRouter>
    </ThemeProvider>
  );
}
