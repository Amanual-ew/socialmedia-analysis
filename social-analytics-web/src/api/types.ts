// These mirror the JSON the C# API sends (property names are camelCase, enums are strings, dates are yyyy-MM-dd).

export type Platform = "Instagram" | "TikTok" | "Facebook";
export const PLATFORMS: Platform[] = ["Instagram", "TikTok", "Facebook"];

export type PostType = "Image" | "Video" | "Reel" | "Story" | "Carousel" | "Text" | "Other";

export type SeriesMetric =
  | "views"
  | "likes"
  | "comments"
  | "shares"
  | "saves"
  | "interactions"
  | "engagementRate"
  | "viralityRate"
  | "followers";

export interface User {
  id: number;
  fullName: string;
  email: string;
  role: string;
}

export interface AuthResponse {
  token: string;
  expiresAt: string;
  user: User;
}

export interface Client {
  id: number;
  name: string;
  industry: string | null;
  createdAt: string;
  accountCount: number;
}

export interface Period {
  from: string;
  to: string;
  previousFrom: string;
  previousTo: string;
}

export interface MetricsSummary {
  views: number;
  likes: number;
  comments: number;
  shares: number;
  saves: number;
  interactions: number;
  posts: number;
  engagementRate: number | null;
  viralityRate: number | null;
  viewsChangePct: number | null;
  followersStart: number | null;
  followersEnd: number | null;
  followersGrowth: number | null;
  followersGrowthPct: number | null;
}

export interface PlatformSummary {
  platform: Platform;
  accountId: number;
  accountName: string;
  source: "daily" | "posts";
  metrics: MetricsSummary;
}

export interface CustomerSummary {
  clientId: number;
  clientName: string;
  total: MetricsSummary;
  platforms: PlatformSummary[];
  rankByViews: number;
  rankByEngagement: number | null;
}

export interface CustomersComparison {
  period: Period;
  customers: CustomerSummary[];
  insights: string[];
}

export interface PostSummary {
  postId: number;
  platform: Platform;
  type: PostType;
  caption: string | null;
  url: string | null;
  publishedAt: string;
  views: number;
  interactions: number;
  engagementRate: number | null;
  viralityRate: number | null;
}

export interface PostTypeSummary {
  type: PostType;
  posts: number;
  views: number;
  avgViews: number;
  engagementRate: number | null;
}

export interface CustomerDetail {
  period: Period;
  clientId: number;
  clientName: string;
  total: MetricsSummary;
  platforms: PlatformSummary[];
  topPosts: PostSummary[];
  postTypes: PostTypeSummary[];
  insights: string[];
}

export interface SeriesPoint {
  date: string;
  value: number | null;
}

export interface CustomerSeries {
  clientId: number;
  clientName: string;
  points: SeriesPoint[];
}

export interface SeriesResult {
  metric: SeriesMetric;
  granularity: "day" | "week";
  platform: Platform | null;
  period: Period;
  series: CustomerSeries[];
}

export interface PostRow {
  postId: number;
  clientId: number;
  clientName: string;
  platform: Platform;
  type: PostType;
  caption: string | null;
  url: string | null;
  publishedAt: string;
  views: number;
  likes: number;
  comments: number;
  shares: number;
  saves: number;
  interactions: number;
  engagementRate: number | null;
  viralityRate: number | null;
}

export interface PostsResult {
  period: Period;
  total: number;
  posts: PostRow[];
}

export const POST_TYPES: PostType[] = ["Image", "Video", "Reel", "Story", "Carousel", "Text", "Other"];

export interface UploadResult {
  uploadId: number;
  accountId: number;
  accountName: string;
  accountCreated: boolean;
  kind: string;
  rowsRead: number;
  rowsImported: number;
  rowsSkipped: number;
  inserted: number;
  updated: number;
  warnings: string[];
  ignoredColumns: string[];
}

export interface UploadRecord {
  id: number;
  fileName: string;
  platform: Platform;
  status: "Pending" | "Processing" | "Completed" | "Failed";
  rowsImported: number;
  errorMessage: string | null;
  uploadedAt: string;
  accountId: number | null;
  accountName: string | null;
  clientName: string | null;
}
