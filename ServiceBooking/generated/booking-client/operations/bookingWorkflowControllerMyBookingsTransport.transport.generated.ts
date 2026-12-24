import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerMyBookingsTransport.metadata.generated.json";
import type { ClientBookingList } from "../booking-workflow/types/ClientBookingList.generated";
export const bookingWorkflowControllerMyBookingsTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerMyBookingsTransport = defineEndpointTransport<void, ClientBookingList>(bookingWorkflowControllerMyBookingsTransportMetadata);
