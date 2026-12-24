import { defineEndpointTransport } from "../runtime/transportRuntime";
import type { EndpointTransportBindingMetadata } from "../runtime/transportTypes";
import metadataJson from "./data/bookingWorkflowControllerOwnerBookingsTransport.metadata.generated.json";
import type { OwnerBookingList } from "../booking-workflow/types/OwnerBookingList.generated";
export const bookingWorkflowControllerOwnerBookingsTransportMetadata = metadataJson as EndpointTransportBindingMetadata;

export const bookingWorkflowControllerOwnerBookingsTransport = defineEndpointTransport<void, OwnerBookingList>(bookingWorkflowControllerOwnerBookingsTransportMetadata);
