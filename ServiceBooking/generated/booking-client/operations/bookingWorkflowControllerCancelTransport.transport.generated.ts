import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerCancelTransport.metadata.generated.json";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";
export const bookingWorkflowControllerCancelTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerCancelTransport = defineEndpointTransport<{ id: string; }, BookingView>(bookingWorkflowControllerCancelTransportMetadata);
