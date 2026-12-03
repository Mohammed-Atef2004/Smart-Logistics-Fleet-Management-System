// ==========================================
// AI-Enhanced Analytics (matches Backend DTOs)
// ==========================================

export interface MaintenanceForecastDto {
  vehicles: VehicleMaintenanceForecastDto[];
  generatedAt: string;
  aiUsed: boolean;
  summary?: string | null;
  recommendation?: string | null;
}

export interface VehicleMaintenanceForecastDto {
  vehicleId: string;
  plateNumber: string;
  model: string;
  year: number;
  status: string;
  odometerReading?: number | null;
  lastCompletedMaintenanceAt?: string | null;
  nextScheduledMaintenanceAt?: string | null;
  daysSinceLastMaintenance: number;
  riskScore: number;
  riskLevel: string;
  predictedMaintenanceDate: string;
  recommendation: string;
  reasons: string[];
}

export interface FuelAnomalyReportDto {
  anomalies: FuelAnomalyDto[];
  vehiclesAnalyzed: number;
  vehiclesWithInsufficientHistory: number;
  generatedAt: string;
  aiUsed: boolean;
  summary?: string | null;
  recommendation?: string | null;
}

export interface FuelAnomalyDto {
  vehicleId: string;
  plateNumber: string;
  readingAt: string;
  liters: number;
  odometerReading: number;
  litersPer100Km: number;
  baselineLitersPer100Km: number;
  deviationPercent: number;
  standardDeviations: number;
  severity: string;
  reasons: string[];
}

export interface ClaimRiskAssessmentDto {
  claimId: string;
  claimNumber: string;
  status: string;
  claimAmount: number;
  currency: string;
  riskScore: number;
  riskLevel: string;
  customerClaimCountLastYear: number;
  customerAverageAmount: number;
  claimsForSameShipment: number;
  hasSupportingDocument: boolean;
  recommendation: string;
  reasons: string[];
  assessedAt: string;
  aiUsed: boolean;
  summary?: string | null;
}

export interface InventoryDemandForecastDto {
  items: InventoryDemandForecastItemDto[];
  lookbackDays: number;
  horizonDays: number;
  generatedAt: string;
  aiUsed: boolean;
  summary?: string | null;
  recommendation?: string | null;
}

export interface InventoryDemandForecastItemDto {
  inventoryItemId: string;
  sku: string;
  productName: string;
  currentQuantity: number;
  reorderThreshold: number;
  outflowUnits: number;
  averageDailyDemand: number;
  forecastUnits: number;
  suggestedReorderPoint: number;
  recommendedOrderQuantity: number;
  daysUntilStockOut?: number | null;
  riskLevel: string;
  recommendation: string;
  reasons: string[];
}

export interface ShipmentEtaPredictionDto {
  shipmentId: string;
  trackingNumber: string;
  status: string;
  destinationCity: string;
  carrierName?: string | null;
  createdAt: string;
  estimatedDeliveryDate?: string | null;
  predictedDeliveryDate?: string | null;
  confidenceScore: number;
  delayRisk: string;
  recommendation: string;
  reasons: string[];
  generatedAt: string;
  aiUsed: boolean;
  summary?: string | null;
}

export interface FleetAssistantAnswerDto {
  answer: string;
  metrics: Record<string, number>;
  dataSources: string[];
  generatedAt: string;
  aiUsed: boolean;
}

export interface ExtractedClaimDocumentDto {
  fileName: string;
  contentType: string;
  claimNumber?: string | null;
  shipmentId?: string | null;
  customerId?: string | null;
  description?: string | null;
  totalAmount?: number | null;
  currency?: string | null;
  documentDate?: string | null;
  items: ExtractedClaimItemDto[];
  warnings: string[];
  model: string;
  aiUsed: boolean;
}

export interface ExtractedClaimItemDto {
  description: string;
  quantity: number;
  unitValue?: number | null;
}

export interface ExtractClaimDocumentRequest {
  fileName: string;
  contentType: string;
  contentBase64: string;
  claimId?: string | null;
}

export interface AskFleetAssistantRequest {
  question: string;
}
