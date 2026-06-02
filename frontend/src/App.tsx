import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { ConfigProvider, Layout, Menu, theme } from 'antd';
import { TrophyOutlined } from '@ant-design/icons';
import { BrowserRouter, Link, Route, Routes, useLocation } from 'react-router-dom';
import enUS from 'antd/locale/en_US';
import LoyaltyPolicyListPage from './pages/LoyaltyPolicyListPage';
import LoyaltyPolicyFormPage from './pages/LoyaltyPolicyFormPage';
import dayjs from 'dayjs';

dayjs.locale('en');

const { Sider, Header, Content } = Layout;

const queryClient = new QueryClient({
  defaultOptions: { queries: { retry: 1, staleTime: 30_000 } },
});

function AppLayout() {
  const location = useLocation();
  const selectedKey = location.pathname.startsWith('/loyalty-policies') ? 'policies' : '';

  return (
    <Layout style={{ minHeight: '100vh' }}>
      <Sider theme="dark" width={220}>
        <div style={{ height: 64, display: 'flex', alignItems: 'center', paddingLeft: 20, color: '#fff', fontSize: 16, fontWeight: 700, gap: 8 }}>
          <TrophyOutlined /> Loyalty Engine
        </div>
        <Menu
          theme="dark"
          mode="inline"
          selectedKeys={[selectedKey]}
          items={[
            {
              key: 'policies',
              icon: <TrophyOutlined />,
              label: <Link to="/loyalty-policies">Loyalty Policies</Link>,
            },
          ]}
        />
      </Sider>

      <Layout>
        <Header style={{ background: '#fff', padding: '0 24px', display: 'flex', alignItems: 'center', justifyContent: 'space-between', borderBottom: '1px solid #f0f0f0' }}>
          <span style={{ fontSize: 14, color: '#666' }}>Campaigns &rsaquo; Loyalty Policies</span>
          <span style={{ fontSize: 13, color: '#888' }}>Backoffice</span>
        </Header>

        <Content style={{ background: '#f5f5f5', minHeight: 'calc(100vh - 64px)' }}>
          <Routes>
            <Route path="/" element={<LoyaltyPolicyListPage />} />
            <Route path="/loyalty-policies" element={<LoyaltyPolicyListPage />} />
            <Route path="/loyalty-policies/new" element={<LoyaltyPolicyFormPage />} />
            <Route path="/loyalty-policies/:id/edit" element={<LoyaltyPolicyFormPage />} />
          </Routes>
        </Content>
      </Layout>
    </Layout>
  );
}

export default function App() {
  return (
    <ConfigProvider locale={enUS} theme={{ algorithm: theme.defaultAlgorithm, token: { colorPrimary: '#1a1a1a' } }}>
      <QueryClientProvider client={queryClient}>
        <BrowserRouter>
          <AppLayout />
        </BrowserRouter>
      </QueryClientProvider>
    </ConfigProvider>
  );
}
