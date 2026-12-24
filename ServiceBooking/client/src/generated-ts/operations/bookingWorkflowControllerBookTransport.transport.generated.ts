import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerBookTransport.metadata.generated.json";
import type { BookingView } from "../booking-workflow/types/BookingView.generated";import type { CreateBookingInput } from "../booking-workflow/types/CreateBookingInput.generated";
export const bookingWorkflowControllerBookTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerBookTransport = defineEndpointTransport<{ slug: string; body: CreateBookingInput; }, BookingView>(bookingWorkflowControllerBookTransportMetadata);
